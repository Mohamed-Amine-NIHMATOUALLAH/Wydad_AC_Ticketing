using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;
using System.ComponentModel.DataAnnotations;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class EditMatchModel : PageModel
    {
        private readonly MatchDAO _matchDAO;
        private readonly CompetitionDAO _competitionDAO;
        private readonly TeamDAO _teamDAO;

        public List<Competition> Competitions { get; set; } = new();
        public List<Team> Teams { get; set; } = new();
        public string? ExistingPhotoUrl { get; set; }

        // New properties for selected teams
        public Team? SelectedHomeTeam { get; set; }
        public Team? SelectedAwayTeam { get; set; }

        public class InputModel
        {
            public int MatchId { get; set; }

            [Required(ErrorMessage = "La compétition est requise.")]
            public int CompetitionId { get; set; }

            [Required(ErrorMessage = "L'équipe domicile est requise.")]
            public int TeamHomeId { get; set; }

            [Required(ErrorMessage = "L'équipe visiteuse est requise.")]
            public int TeamVisitorId { get; set; }

            [Required(ErrorMessage = "Le lieu du match est requis.")]
            public string MatchLocation { get; set; } = string.Empty;

            [Required(ErrorMessage = "La date et l'heure sont requises.")]
            public DateTime MatchDateTime { get; set; }
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        [BindProperty]
        public IFormFile? LogoFile { get; set; }

        public EditMatchModel(IConfiguration config)
        {
            _matchDAO = new MatchDAO(config);
            _competitionDAO = new CompetitionDAO(config);
            _teamDAO = new TeamDAO(config);
        }

        public IActionResult OnGet(int id)
        {
            var match = _matchDAO.GetMatchById(id);
            if (match == null)
            {
                TempData["Error"] = "Match introuvable.";
                return RedirectToPage("/Admin/ListeMatch");
            }

            Input = new InputModel
            {
                MatchId = match.Id,
                CompetitionId = match.Competition?.id ?? 0,
                TeamHomeId = match.TeamHome?.Id ?? 0,
                TeamVisitorId = match.TeamVisitor?.Id ?? 0,
                MatchLocation = match.MatchLocation,
                MatchDateTime = match.MatchDateTime
            };

            // Store selected teams for display
            SelectedHomeTeam = match.TeamHome;
            SelectedAwayTeam = match.TeamVisitor;

            Competitions = _competitionDAO.GetAllCompetitions();
            Teams = _teamDAO.GetAllTeams();

            if (match.Photo != null && match.Photo.Length > 0)
            {
                var mime = (match.Photo[0] == 0xFF && match.Photo[1] == 0xD8) ? "image/jpeg" : "image/png";
                ExistingPhotoUrl = $"data:{mime};base64,{Convert.ToBase64String(match.Photo)}";
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                LoadDropdowns();
                return Page();
            }

            if (Input.TeamHomeId == Input.TeamVisitorId)
            {
                ModelState.AddModelError(string.Empty, "L'équipe domicile et l'équipe visiteuse ne peuvent pas être identiques.");
                LoadDropdowns();
                return Page();
            }

            var match = _matchDAO.GetMatchById(Input.MatchId);
            if (match == null)
            {
                TempData["Error"] = "Match introuvable.";
                return RedirectToPage("/Admin/ListeMatch");
            }

            // Update match properties
            match.Competition = _competitionDAO.GetByID(Input.CompetitionId);
            match.TeamHome = _teamDAO.GetByID(Input.TeamHomeId);
            match.TeamVisitor = _teamDAO.GetByID(Input.TeamVisitorId);
            match.MatchLocation = Input.MatchLocation;
            match.MatchDateTime = Input.MatchDateTime;

            // Handle photo update if provided
            if (LogoFile != null && LogoFile.Length > 0)
            {
                using var ms = new MemoryStream();
                LogoFile.CopyTo(ms);
                match.Photo = ms.ToArray();
            }

            bool updated = _matchDAO.UpdateMatch(match);
            if (updated)
            {
                TempData["Success"] = "Match mis à jour avec succès.";
            }
            else
            {
                TempData["Error"] = "Erreur lors de la mise à jour.";
            }

            return RedirectToPage("/Admin/ListeMatch");
        }

        private void LoadDropdowns()
        {
            Competitions = _competitionDAO.GetAllCompetitions();
            Teams = _teamDAO.GetAllTeams();

            // Load selected teams if IDs are set
            if (Input.TeamHomeId > 0)
                SelectedHomeTeam = _teamDAO.GetByID(Input.TeamHomeId);
            if (Input.TeamVisitorId > 0)
                SelectedAwayTeam = _teamDAO.GetByID(Input.TeamVisitorId);
        }
    }
}