using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;
using Microsoft.Extensions.Logging;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class ListMatchZonePricesModel : PageModel
    {
        private readonly MatchZonePriceDAO _matchZonePriceDAO;
        private readonly MatchDAO _matchDAO;
        private readonly ILogger<ListMatchZonePricesModel> _logger;

        public List<MatchZonePriceGroup> MatchGroups { get; set; } = new();

        [TempData]
        public string SuccessMessage { get; set; }

        public ListMatchZonePricesModel(IConfiguration config, ILogger<ListMatchZonePricesModel> logger, ILoggerFactory loggerFactory)
        {
            var matchZonePriceLogger = loggerFactory.CreateLogger<MatchZonePriceDAO>();
            var matchLogger = loggerFactory.CreateLogger<MatchDAO>();

            _matchZonePriceDAO = new MatchZonePriceDAO(config, matchZonePriceLogger);
            _matchDAO = new MatchDAO(config, matchLogger);
            _logger = logger;
        }

        public void OnGet()
        {
            try
            {
                // Récupérer tous les matches
                var allMatches = _matchDAO.GetAllMatches();

                foreach (var match in allMatches)
                {
                    // Récupérer les prix des zones pour ce match
                    var zonePrices = _matchZonePriceDAO.GetAllForMatch(match.Id);

                    if (zonePrices.Any())
                    {
                        MatchGroups.Add(new MatchZonePriceGroup
                        {
                            Match = match,
                            ZonePrices = zonePrices
                        });
                    }
                }

                // Trier par date de match (du plus récent au plus ancien)
                MatchGroups = MatchGroups
                    .OrderByDescending(g => g.Match.MatchDateTime)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement de la liste des prix par zone");
                ModelState.AddModelError("", "Une erreur s'est produite lors du chargement des données.");
            }
        }
    }

    public class MatchZonePriceGroup
    {
        public Match Match { get; set; }
        public List<MatchZonePrice> ZonePrices { get; set; }
    }
}