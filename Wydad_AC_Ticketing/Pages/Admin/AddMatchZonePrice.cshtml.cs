using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Wydad_AC_Ticketing.DATA;
using Microsoft.Extensions.Logging;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class AddMatchZonePriceModel : PageModel
    {
        private readonly MatchZonePriceDAO _matchZonePriceDAO;
        private readonly MatchDAO _matchDAO;
        private readonly ZoneStadeDAO _zoneStadeDAO;
        private readonly ILogger<AddMatchZonePriceModel> _logger;

        public List<Match> matches { get; set; }
        public List<ZoneStade> zoneStades { get; set; }

        public AddMatchZonePriceModel(IConfiguration config, ILogger<AddMatchZonePriceModel> logger, ILoggerFactory loggerFactory)
        {
            // Initialisation des DAOs avec les loggers appropriés
            var matchZonePriceLogger = loggerFactory.CreateLogger<MatchZonePriceDAO>();
            var matchLogger = loggerFactory.CreateLogger<MatchDAO>();
            var zoneStadeLogger = loggerFactory.CreateLogger<ZoneStadeDAO>();

            _matchZonePriceDAO = new MatchZonePriceDAO(config, matchZonePriceLogger);
            _matchDAO = new MatchDAO(config, matchLogger);
            _zoneStadeDAO = new ZoneStadeDAO(config, zoneStadeLogger);
            _logger = logger;

            Input = new InputModel();
            ErrorMessage = string.Empty;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        [TempData]
        public string SuccessMessage { get; set; }

        public string ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Match ID is required")]
            [Display(Name = "Match ID")]
            public int MatchId { get; set; }

            [Required(ErrorMessage = "Zone Stade ID is required")]
            [Display(Name = "Zone Stade ID")]
            public int ZoneStadeId { get; set; }

            [Required(ErrorMessage = "Price is required")]
            [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than zero")]
            [Display(Name = "Price")]
            public decimal Price { get; set; }

            [Display(Name = "Status")]
            public string? Status { get; set; }
        }

        public void OnGet()
        {
            Input = new InputModel();
            matches = _matchDAO.GetAllMatches();
            zoneStades = _zoneStadeDAO.GetAllZones();
        }

        public IActionResult OnPost()
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    // Recharger les données pour les listes déroulantes
                    matches = _matchDAO.GetAllMatches();
                    zoneStades = _zoneStadeDAO.GetAllZones();
                    return Page();
                }

                // Vérifier si cette combinaison Match+Zone existe déjà
                if (_matchZonePriceDAO.ExistsForMatchAndZone(Input.MatchId, Input.ZoneStadeId))
                {
                    ModelState.AddModelError("Input.MatchId", "Cette zone a déjà un prix pour ce match.");
                    matches = _matchDAO.GetAllMatches();
                    zoneStades = _zoneStadeDAO.GetAllZones();
                    return Page();
                }

                // Créer l'objet MatchZonePrice
                var matchZonePrice = new MatchZonePrice(
                    Input.MatchId,
                    Input.ZoneStadeId,
                    Input.Price,
                    Input.Status ?? "Available"
                );

                // Ajouter dans la base de données
                if (_matchZonePriceDAO.AddMatchZonePrice(matchZonePrice))
                {
                    SuccessMessage = "Prix de la zone ajouté avec succès !";
                    return RedirectToPage("/Admin/AddMatchZonePrice");
                }
                else
                {
                    ErrorMessage = "Une erreur s'est produite lors de l'ajout. Veuillez réessayer.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'ajout du prix de zone");
                ErrorMessage = "Une erreur s'est produite : " + ex.Message;
            }

            // Recharger les données en cas d'erreur
            matches = _matchDAO.GetAllMatches();
            zoneStades = _zoneStadeDAO.GetAllZones();
            return Page();
        }
    }
}