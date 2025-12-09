using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;
using Wydad_AC_Ticketing.Services;
using Microsoft.AspNetCore.Http;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class AddCompetitionModel : PageModel
    {
        private readonly CompetitionDAO _competitionDAO;

        public AddCompetitionModel(IConfiguration config)
        {
            _competitionDAO = new CompetitionDAO(config);
        }

        [BindProperty]
        public InputModel Input { get; set; }

        [BindProperty]
        [Required(ErrorMessage = "Please select a logo")]
        public IFormFile LogoFile { get; set; }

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

        public void OnGet()
        {
            Input = new InputModel();

        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                // Process logo file
                byte[] logoBytes = null;
                if (LogoFile != null && LogoFile.Length > 0)
                {
                    logoBytes = await PhotoService.ProcessProfilePhotoAsync(LogoFile);
                }

                Competition newCompetition = new Competition(
                    Input.name,
                    logoBytes,
                    Input.type,
                    Input.region
                );
                if(_competitionDAO.nameExists(Input.name))
                {
                    ErrorMessage = "Competition name already exists.";
                    return Page();
                }
                if (_competitionDAO.AddCompetition(newCompetition))
                {
                    TempData["SuccessMessage"] = "Competition added successfully!";
                    return RedirectToPage("/Admin/AccueilAdmin"); // Rediriger vers une page appropriée
                }
                else
                {
                    ErrorMessage = "Failed to add competition.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Error: {ex.Message}";
            }

            return Page();
        }
    }
}