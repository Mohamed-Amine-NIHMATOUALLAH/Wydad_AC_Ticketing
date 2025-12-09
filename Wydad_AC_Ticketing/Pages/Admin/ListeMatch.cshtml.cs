using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Org.BouncyCastle.Utilities.IO;
using System.ComponentModel.DataAnnotations;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class ListeMatchModel : PageModel
    {
        private readonly MatchDAO _matchDAO;

        public List<Match> Matches { get; set; }
        public class InputModel
        {
            public int MatchId { get; set; }
            public string Action { get; set; }
        }
        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();


        public ListeMatchModel(IConfiguration config)
        {
            _matchDAO = new MatchDAO(config);
        }

        public void OnGet()
        {
            Matches = _matchDAO.GetAllMatches();
            Input = new InputModel();

        }
        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                Matches = _matchDAO.GetAllMatches();
                return Page();
            }

            // Handle "AddMatch" globally (no MatchId needed)
            if (Input.Action == "AddMatch")
            {
                return RedirectToPage("/Admin/AddMatch");
            }

            // Handle actions that require a MatchId
            if (Input.MatchId == 0)
            {
                Matches = _matchDAO.GetAllMatches();
                return Page();
            }

            var matchSelected = _matchDAO.GetMatchById(Input.MatchId);
            if (matchSelected == null)
            {
                TempData["Error"] = "Match non trouvé.";
                return RedirectToPage();
            }

            if (Input.Action == "UpdateMatch")
            {
                return RedirectToPage("/Admin/EditMatch", new { id = matchSelected.Id });
            }

            if (Input.Action == "deleteMatch")
            {
                bool isDeleted = _matchDAO.DeleteMatch(matchSelected.Id);
                TempData["Success"] = isDeleted
                    ? "Match supprimé avec succès."
                    : "Erreur lors de la suppression du match.";
                return RedirectToPage();
            }

            Matches = _matchDAO.GetAllMatches();
            return Page();
        }
    }
}
