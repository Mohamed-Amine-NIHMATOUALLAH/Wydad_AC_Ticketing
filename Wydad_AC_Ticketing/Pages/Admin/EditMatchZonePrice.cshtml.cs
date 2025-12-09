using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class EditMatchZonePriceModel : PageModel
    {
        private readonly MatchZonePriceDAO _matchZonePriceDAO;
        private readonly MatchDAO _matchDAO;
        private readonly ZoneStadeDAO _zoneStadeDAO;
        private readonly ILogger<EditMatchZonePriceModel> _logger;

        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        [BindProperty]
        public InputModel Input { get; set; }

        public MatchZonePrice MatchZonePrice { get; set; }
        public Match Match { get; set; }
        public ZoneStade ZoneStade { get; set; }

        public string ErrorMessage { get; set; }

        public EditMatchZonePriceModel(IConfiguration config, ILogger<EditMatchZonePriceModel> logger, ILoggerFactory loggerFactory)
        {
            var matchZonePriceLogger = loggerFactory.CreateLogger<MatchZonePriceDAO>();
            var matchLogger = loggerFactory.CreateLogger<MatchDAO>();
            var zoneStadeLogger = loggerFactory.CreateLogger<ZoneStadeDAO>();

            _matchZonePriceDAO = new MatchZonePriceDAO(config, matchZonePriceLogger);
            _matchDAO = new MatchDAO(config, matchLogger);
            _zoneStadeDAO = new ZoneStadeDAO(config, zoneStadeLogger);
            _logger = logger;

            Input = new InputModel();
        }

        public class InputModel
        {
            [Required(ErrorMessage = "Le prix est requis")]
            [Range(0.01, double.MaxValue, ErrorMessage = "Le prix doit être supérieur à 0")]
            public decimal Price { get; set; }

            [Required(ErrorMessage = "Le statut est requis")]
            public string Status { get; set; }
        }

        public IActionResult OnGet()
        {
            try
            {
                // Récupérer le MatchZonePrice
                MatchZonePrice = _matchZonePriceDAO.GetById(Id);

                if (MatchZonePrice == null)
                {
                    ErrorMessage = "Prix de zone non trouvé.";
                    return RedirectToPage("/Admin/ListMatchZonePrices");
                }

                // Récupérer les objets associés
                Match = _matchDAO.GetMatchById(MatchZonePrice.MatchId);
                ZoneStade = _zoneStadeDAO.GetByID(MatchZonePrice.ZoneStadeId);

                // Pré-remplir le formulaire
                Input.Price = MatchZonePrice.Price;
                Input.Status = MatchZonePrice.Status;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement du prix de zone ID: {Id}", Id);
                ErrorMessage = "Une erreur s'est produite lors du chargement des données.";
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    // Recharger les données pour les affichages
                    LoadData();
                    return Page();
                }

                // Récupérer l'objet existant
                var existingPrice = _matchZonePriceDAO.GetById(Id);
                if (existingPrice == null)
                {
                    ErrorMessage = "Prix de zone non trouvé.";
                    LoadData();
                    return Page();
                }

                // Mettre à jour l'objet
                existingPrice.Price = Input.Price;
                existingPrice.Status = Input.Status;

                // Enregistrer les modifications
                if (_matchZonePriceDAO.UpdateMatchZonePrice(existingPrice))
                {
                    TempData["SuccessMessage"] = "Prix de zone mis à jour avec succès !";
                    return RedirectToPage("/Admin/ListMatchZonePrices");
                }
                else
                {
                    ErrorMessage = "Échec de la mise à jour. Veuillez réessayer.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la mise à jour du prix de zone ID: {Id}", Id);
                ErrorMessage = "Une erreur s'est produite : " + ex.Message;
            }

            LoadData();
            return Page();
        }

        private void LoadData()
        {
            MatchZonePrice = _matchZonePriceDAO.GetById(Id);
            if (MatchZonePrice != null)
            {
                Match = _matchDAO.GetMatchById(MatchZonePrice.MatchId);
                ZoneStade = _zoneStadeDAO.GetByID(MatchZonePrice.ZoneStadeId);
            }
        }
    }
}