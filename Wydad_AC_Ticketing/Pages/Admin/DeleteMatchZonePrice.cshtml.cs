using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Microsoft.Extensions.Logging;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class DeleteMatchZonePriceModel : PageModel
    {
        private readonly MatchZonePriceDAO _matchZonePriceDAO;
        private readonly ILogger<DeleteMatchZonePriceModel> _logger;

        [BindProperty(SupportsGet = true)]
        public int Id { get; set; }

        public string ErrorMessage { get; set; }

        public DeleteMatchZonePriceModel(IConfiguration config, ILogger<DeleteMatchZonePriceModel> logger, ILoggerFactory loggerFactory)
        {
            var daoLogger = loggerFactory.CreateLogger<MatchZonePriceDAO>();
            _matchZonePriceDAO = new MatchZonePriceDAO(config, daoLogger);
            _logger = logger;
        }

        public IActionResult OnGet()
        {
            try
            {
                // Vérifier si l'élément existe
                var matchZonePrice = _matchZonePriceDAO.GetById(Id);
                if (matchZonePrice == null)
                {
                    TempData["ErrorMessage"] = "Prix de zone non trouvé.";
                    return RedirectToPage("/Admin/ListMatchZonePrices");
                }

                // Supprimer l'élément
                if (_matchZonePriceDAO.DeleteMatchZonePrice(Id))
                {
                    TempData["SuccessMessage"] = "Prix de zone supprimé avec succès !";
                }
                else
                {
                    TempData["ErrorMessage"] = "Échec de la suppression.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression du prix de zone ID: {Id}", Id);
                TempData["ErrorMessage"] = "Une erreur s'est produite lors de la suppression.";
            }

            return RedirectToPage("/Admin/ListMatchZonePrices");
        }
    }
}