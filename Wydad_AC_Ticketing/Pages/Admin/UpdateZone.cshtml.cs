using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class UpdateZoneModel : PageModel
    {
        private readonly ZoneStadeDAO _zonestadeDAO;

        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        [BindProperty]
        public InputModel Input { get; set; }

        public UpdateZoneModel(IConfiguration config)
        {
            _zonestadeDAO = new ZoneStadeDAO(config);
        }

        public class InputModel
        {
            [Required(ErrorMessage = "Le nom est requis")]
            [StringLength(100, ErrorMessage = "Le nom ne peut pas dépasser 100 caractères")]
            public string Name { get; set; }

            [Required(ErrorMessage = "Le type est requis")]
            public string type { get; set; }

            [Required(ErrorMessage = "La capacité est requise")]
            [Range(1, int.MaxValue, ErrorMessage = "La capacité doit être supérieure à 0")]
            public int Capacity { get; set; }
        }

        public IActionResult OnGet()
        {
            var zone = _zonestadeDAO.GetByID(Id);

            if (zone == null)
            {
                return NotFound();
            }

            Input = new InputModel
            {
                Name = zone.Name,
                type = zone.type, 
                Capacity = zone.Capacity
            };

            return Page();
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var zone = _zonestadeDAO.GetByID(Id);

            if (zone == null)
            {
                return NotFound();
            }

            // Vérifier si le nom existe déjà (sauf si c'est le même nom)
            if (_zonestadeDAO.nameExists(Input.Name) &&
                !Input.Name.Equals(zone.Name, StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("Input.Name", "Le nom de la zone existe déjà.");
                return Page();
            }

            zone.Name = Input.Name;
            zone.type = Input.type;
            zone.Capacity = Input.Capacity;

            bool isUpdated = _zonestadeDAO.UpdateZoneStade(zone);

            if (!isUpdated)
            {
                ModelState.AddModelError(string.Empty, "Erreur lors de la mise à jour de la zone.");
                return Page();
            }

            return RedirectToPage("/Admin/AccueilAdmin");
        }
    }
}