using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Wydad_AC_Ticketing.DATA;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class AddZoneModel : PageModel
    {
        private readonly ZoneStadeDAO _zoneStadeDAO;

        public AddZoneModel(IConfiguration config)
        {
            _zoneStadeDAO = new ZoneStadeDAO(config);
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public class InputModel
        {
            [Required]
            public string ZoneName { get; set; }
            [Required]
            public int Capacity { get; set; }
            public string ZoneType { get; set; }
        }
        public void OnGet()
        {
            Input = new InputModel();
        }
        
        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }
           if(_zoneStadeDAO.nameExists(Input.ZoneName))
            {
                ModelState.AddModelError(string.Empty, "Le nom de la zone existe déjà.");
                return Page();
            }
            
                var newZone = new Wydad_AC_Ticketing.Models.ZoneStade
                {
                    Name = Input.ZoneName,
                    Capacity = Input.Capacity,
                    type = Input.ZoneType
                };
                bool isAdded = _zoneStadeDAO.AddZoneStade(newZone);
                if (!isAdded)
                {
                    ModelState.AddModelError(string.Empty, "Erreur lors de l'ajout de la zone.");
                    return Page();
                }
            
            return RedirectToPage("/Admin/AccueilAdmin");
        }

    }
}
