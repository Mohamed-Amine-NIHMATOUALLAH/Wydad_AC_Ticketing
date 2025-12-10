using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages.User
{
    public class UserListeMatchModel : PageModel
    {
        private readonly MatchDAO _matchDAO;
        private readonly CompetitionDAO _competitionDAO;
        private readonly MatchZonePriceDAO _matchZonePriceDAO;

        public List<Match> Matches { get; set; }
        public List<Competition> Competitions { get; set; }
        public List<MatchZonePrice> MatchZonePrices { get; set; }
        public int UserId { get; set; }

        public UserListeMatchModel(IConfiguration config)
        {
            _matchDAO = new MatchDAO(config);
            _competitionDAO = new CompetitionDAO(config);
            _matchZonePriceDAO = new MatchZonePriceDAO(config);
        }

        public IActionResult OnGet()
        {
            try
            {

                // 3. Charger les données
                Matches = _matchDAO.GetAllMatches();
                Competitions = _competitionDAO.GetAllCompetitions();
                MatchZonePrices = _matchZonePriceDAO.GetAllMatchZonePrices();

                // 4. Filtrer les matchs futurs
                Matches = Matches?.Where(m => m.MatchDateTime >= DateTime.Now).ToList() ?? new List<Match>();

                return Page();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans OnGet: {ex.Message}");
                ModelState.AddModelError("", "Une erreur est survenue lors du chargement des matchs.");

                // Initialiser les listes vides
                Matches = new List<Match>();
                Competitions = new List<Competition>();
                MatchZonePrices = new List<MatchZonePrice>();

                return Page();
            }
        }

        public IActionResult OnPostSelectMatch(int matchId)
        {
            // Récupérer userId depuis la session
            var userId = HttpContext.Session.GetInt32("UserId");

            if (matchId > 0 && userId.HasValue)
            {
                return RedirectToPage("/User/Reservation", new { matchId = matchId, userId = userId.Value });
            }

            return RedirectToPage("/Account/Login");
        }
    }
}