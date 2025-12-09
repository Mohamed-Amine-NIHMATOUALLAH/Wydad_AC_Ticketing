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

        public void OnGet(int id)
        {
            var match = _matchDAO.GetMatchById(id);
            if (match == null)
            {
                RedirectToPage("/Admin/ListeMatch");
                return;
            }

            // ? CORRECTION : Assigner les bonnes valeurs
            Input = new InputModel
            {
                MatchId = match.Id,
                CompetitionId = match.Competition.id,
                TeamHomeId = match.TeamHome.Id,        
                TeamVisitorId = match.TeamVisitor.Id,  
                MatchLocation = match.MatchLocation,
                MatchDateTime = match.MatchDateTime
            };

            Competitions = _competitionDAO.GetAllCompetitions();
            Teams = _teamDAO.GetAllTeams();

            if (match.Photo != null && match.Photo.Length > 0)
            {
                var mime = (match.Photo[0] == 0xFF && match.Photo[1] == 0xD8) ? "image/jpeg" : "image/png";
                ExistingPhotoUrl = $"data:{mime};base64,{Convert.ToBase64String(match.Photo)}";
            }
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

            // ? CORRECTION : Mettre à jour correctement les objets
            match.Competition.id = Input.CompetitionId;
            match.TeamHome.Id = Input.TeamHomeId;          // ? Corrigé
            match.TeamVisitor.Id = Input.TeamVisitorId;    // ? Corrigé
            match.MatchLocation = Input.MatchLocation;
            match.MatchDateTime = Input.MatchDateTime;

            // Gérer la nouvelle photo si fournie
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
        }
    }
}