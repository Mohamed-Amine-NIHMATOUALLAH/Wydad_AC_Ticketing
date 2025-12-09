using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;
using Wydad_AC_Ticketing.Services;
using Microsoft.AspNetCore.Http;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class EditCompetitionModel : PageModel
    {
        private readonly CompetitionDAO _competitionDAO;
        
        [BindProperty]
        public IFormFile LogoFile { get; set; }

        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        public Competition Competition { get; set; }

        public EditCompetitionModel(IConfiguration config)
        {
            _competitionDAO = new CompetitionDAO(config);
        }

        [BindProperty]
        public InputModel Input { get; set; }

        // Pas de [Required] ici !

        public string ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Name is required")]
            public string name { get; set; }

            [Required(ErrorMessage = "Please select the type")]
            public string type { get; set; }

            [Required(ErrorMessage = "Please select the region")]
            public string region { get; set; }
        }

        public IActionResult OnGet()
        {
            Competition = _competitionDAO.GetByID(Id);

            if (Competition == null)
            {
                return NotFound();
            }

            // Initialiser Input avec les valeurs existantes
            Input = new InputModel
            {
                name = Competition.name,
                type = Competition.type,
                region = Competition.region
            };

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // D'abord, récupérer la compétition existante
            Competition = _competitionDAO.GetByID(Id);

            if (Competition == null)
            {
                return NotFound();
            }

            // Valider manuellement le ModelState pour LogoFile
            // On ne veut pas que LogoFile soit requis
            if (ModelState.ContainsKey("LogoFile"))
            {
                ModelState["LogoFile"].Errors.Clear();
                ModelState["LogoFile"].ValidationState = Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Valid;
            }

            if (!ModelState.IsValid)
            {
                // Afficher seulement les erreurs pour Input.name, Input.type, Input.region
                return Page();
            }

            try
            {
                // Récupérer la compétition existante à nouveau pour être sûr
                Competition existingCompetition = _competitionDAO.GetByID(Id);
                if (existingCompetition == null)
                {
                    return NotFound();
                }

                // Vérifier si le nom existe déjà (sauf pour cette compétition)
                if (_competitionDAO.nameExists(Input.name) && Input.name != existingCompetition.name)
                {
                    Competition = existingCompetition;
                    ErrorMessage = "Competition name already exists.";
                    return Page();
                }

                // Traitement du logo
                byte[] logoBytes = existingCompetition.logo; // Par défaut, conserver le logo existant

                // Si un nouveau logo est uploadé, le traiter
                if (LogoFile != null && LogoFile.Length > 0)
                {
                    try
                    {
                        logoBytes = await PhotoService.ProcessProfilePhotoAsync(LogoFile);
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("LogoFile", ex.Message);
                        return Page();
                    }
                }
                // Si LogoFile est null, on conserve le logo existant

                // Créer l'objet mis à jour
                Competition updatedCompetition = new Competition(
                    existingCompetition.id,
                    Input.name,
                    logoBytes,
                    Input.type,
                    Input.region
                );

                // Mettre à jour dans la base
                bool success = _competitionDAO.UpdateCompetition(updatedCompetition);

                if (success)
                {
                    return RedirectToPage("/Admin/AccueilAdmin");
                }
                else
                {
                    Competition = existingCompetition;
                    ErrorMessage = "Failed to update competition.";
                    return Page();
                }
            }
            catch (Exception ex)
            {
                Competition = _competitionDAO.GetByID(Id);
                ErrorMessage = $"Error: {ex.Message}";
                return Page();
            }
        }
    }
}