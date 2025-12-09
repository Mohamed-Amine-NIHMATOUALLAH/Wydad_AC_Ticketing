using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;
using Wydad_AC_Ticketing.Services;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class AddMatchModel : PageModel
    {
        private readonly MatchDAO _matchDAO;
        private readonly CompetitionDAO _competitionDAO;
        private readonly TeamDAO _teamDAO;

        public List<Competition> Competitions { get; set; }
        public List<Team> Teams { get; set; }

        [BindProperty]
        public InputModel Input { get; set; }

        [BindProperty]
        [Display(Name = "Match Photo")]
        public IFormFile LogoFile { get; set; }

        public AddMatchModel(IConfiguration config)
        {
            _matchDAO = new MatchDAO(config);
            _competitionDAO = new CompetitionDAO(config);
            _teamDAO = new TeamDAO(config);
        }

        public class InputModel
        {
            [Required(ErrorMessage = "Home team is required")]
            [Display(Name = "Home Team")]
            public int TeamHomeId { get; set; }

            [Required(ErrorMessage = "Visitor team is required")]
            [Display(Name = "Visitor Team")]
            public int TeamVisitorId { get; set; }

            [Required(ErrorMessage = "Match date and time is required")]
            [Display(Name = "Match Date & Time")]
            public DateTime MatchDateTime { get; set; }

            [Required(ErrorMessage = "Match location is required")]
            [Display(Name = "Match Location")]
            public string MatchLocation { get; set; }

            [Required(ErrorMessage = "Competition is required")]
            [Display(Name = "Competition")]
            public int CompetitionId { get; set; }
        }

        public void OnGet()
        {
            LoadData();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                LoadData();
                return Page();
            }

            // Vérifier que les deux équipes sont différentes
            if (Input.TeamHomeId == Input.TeamVisitorId)
            {
                ModelState.AddModelError(string.Empty, "Home team and visitor team must be different.");
                LoadData();
                return Page();
            }

            byte[] logoData = null;
            if (LogoFile != null && LogoFile.Length > 0)
            {
                try
                {
                    logoData = await PhotoService.ProcessProfilePhotoAsync(LogoFile);
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError("LogoFile", ex.Message);
                    LoadData();
                    return Page();
                }
            }

            // Récupérer les objets complets
            var teamHome = _teamDAO.GetByID(Input.TeamHomeId);
            var teamVisitor = _teamDAO.GetByID(Input.TeamVisitorId);
            var competition = _competitionDAO.GetByID(Input.CompetitionId);

            if (teamHome == null || teamVisitor == null || competition == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid team or competition selected.");
                LoadData();
                return Page();
            }

            // Vérifier si le match existe déjà
            var existingMatch = _matchDAO.matchExists(teamHome, teamVisitor);
            if (existingMatch)
            {
                ModelState.AddModelError(string.Empty, "Un match entre ces équipes existe déjà.");
                LoadData();
                return Page();
            }

            // Créer le nouveau match
            var newMatch = new Match
            {
                TeamHome = teamHome,
                TeamVisitor = teamVisitor,
                MatchDateTime = Input.MatchDateTime,
                MatchLocation = Input.MatchLocation,
                Competition = competition,
                Photo = logoData
            };

            // Ajouter le match
            bool isAdded = _matchDAO.AddMatch(newMatch);
            if (!isAdded)
            {
                ModelState.AddModelError(string.Empty, "Erreur lors de l'ajout du match.");
                LoadData();
                return Page();
            }

            return RedirectToPage("/Admin/AccueilAdmin");
        }

        private void LoadData()
        {
            Competitions = _competitionDAO.GetAllCompetitions();
            Teams = _teamDAO.GetAllTeams();
        }
    }
}