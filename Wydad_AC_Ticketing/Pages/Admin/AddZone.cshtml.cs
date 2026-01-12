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
            Console.WriteLine("=== AddZoneModel constructeur ===");
            _zoneStadeDAO = new ZoneStadeDAO(config);
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Le nom de la zone est requis")]
            [Display(Name = "Nom de la zone")]
            public string ZoneName { get; set; }

            [Required(ErrorMessage = "La capacité est requise")]
            [Range(1, 50000, ErrorMessage = "La capacité doit être entre 1 et 50,000")]
            [Display(Name = "Capacité")]
            public int Capacity { get; set; } = 100;

            [Required(ErrorMessage = "Le type de zone est requis")]
            [Display(Name = "Type de zone")]
            public string ZoneType { get; set; } = "Pelouse";
        }

        public void OnGet()
        {
            Console.WriteLine("=== OnGet appelé ===");
            Input = new InputModel
            {
                Capacity = 100,
                ZoneType = "Pelouse"
            };
        }

        public IActionResult OnPost()
        {
            try
            {
                Console.WriteLine("=== DEBUT OnPost ===");
                Console.WriteLine($"Input est null? {Input == null}");

                if (Input != null)
                {
                    Console.WriteLine($"ZoneName: '{Input.ZoneName}'");
                    Console.WriteLine($"Capacity: {Input.Capacity}");
                    Console.WriteLine($"ZoneType: '{Input.ZoneType}'");
                }

                Console.WriteLine($"ModelState.IsValid: {ModelState.IsValid}");
                Console.WriteLine($"Nombre d'erreurs: {ModelState.ErrorCount}");

                if (!ModelState.IsValid)
                {
                    Console.WriteLine("=== ERREURS DE VALIDATION ===");
                    foreach (var key in ModelState.Keys)
                    {
                        var state = ModelState[key];
                        if (state.Errors.Count > 0)
                        {
                            Console.WriteLine($"Champ '{key}':");
                            foreach (var error in state.Errors)
                            {
                                Console.WriteLine($"  - {error.ErrorMessage}");
                            }
                        }
                    }
                    return Page();
                }

                Console.WriteLine("Vérification si le nom existe...");
                if (_zoneStadeDAO.nameExists(Input.ZoneName))
                {
                    Console.WriteLine("Le nom existe déjà!");
                    ModelState.AddModelError(string.Empty, "Le nom de la zone existe déjà.");
                    return Page();
                }

                Console.WriteLine("Création de la zone...");
                var newZone = new Wydad_AC_Ticketing.Models.ZoneStade
                {
                    Name = Input.ZoneName,
                    Capacity = Input.Capacity,
                    type = Input.ZoneType
                };

                Console.WriteLine($"Appel AddZoneStade - Name: {newZone.Name}, type: {newZone.type}, Capacity: {newZone.Capacity}");
                bool isAdded = _zoneStadeDAO.AddZoneStade(newZone);
                Console.WriteLine($"Résultat AddZoneStade: {isAdded}");

                if (!isAdded)
                {
                    Console.WriteLine("Erreur lors de l'ajout!");
                    ModelState.AddModelError(string.Empty, "Erreur lors de l'ajout de la zone.");
                    return Page();
                }

                Console.WriteLine($"Zone ajoutée avec succès: {newZone.Name} (ID: {newZone.Id})");
                Console.WriteLine("Redirection vers AccueilAdmin...");
                return RedirectToPage("/Admin/AccueilAdmin");
            }
            catch (Exception ex)
            {
                Console.WriteLine("=== EXCEPTION ===");
                Console.WriteLine($"Message: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"InnerException: {ex.InnerException.Message}");
                }
                ModelState.AddModelError(string.Empty, $"Erreur: {ex.Message}");
                return Page();
            }
        }
    }
}