using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class AccueilAdminModel : PageModel
    {
        private readonly CompetitionDAO _competitionDAO;
        private readonly TeamDAO _TeamDAO;
        private readonly ZoneStadeDAO _zoneStadeDAO;
        public List<Competition> Competitions { get; set; }
        public List<Team> Teams { get; set; }
        public List<ZoneStade> Zones { get; set; }



        [BindProperty]
        public InputModel Input { get; set; }

        public class InputModel
        {
            public int competitionId { get; set; }
            public int teamId { get; set; }
            public int zoneId { get; set; } 
            public string Action { get; set; }
        }

        // Construction minimale — initialise également _zoneStadeDAO
        public AccueilAdminModel(IConfiguration config)
        {
            _competitionDAO = new CompetitionDAO(config);
            _TeamDAO = new TeamDAO(config);
            _zoneStadeDAO = new ZoneStadeDAO(config); 
        }

        public void OnGet()
        {
            Competitions = _competitionDAO.GetAllCompetitions();
            Teams = _TeamDAO.GetAllTeams();
            Zones = _zoneStadeDAO.GetAllZones();
        }

        public IActionResult OnPost()
        {
            // Si action sur une compétition
            if (Input.competitionId > 0)
            {
                var competitionSelected = _competitionDAO.GetByID(Input.competitionId);

                if (competitionSelected == null)
                {
                    ModelState.AddModelError("", "Compétition introuvable");
                    Competitions = _competitionDAO.GetAllCompetitions();
                    Teams = _TeamDAO.GetAllTeams();
                    return Page();
                }

                if (Input.Action == "edit")
                {
                    return RedirectToPage("/Admin/EditCompetition", new { id = competitionSelected.id });
                }

                if (Input.Action == "delete")
                {
                    _competitionDAO.DeleteCompetition(competitionSelected.id);
                    TempData["Message"] = "Compétition supprimée avec succès.";
                    return RedirectToPage("/Admin/AccueilAdmin");
                }
            }

            // Si action sur une équipe
            if (Input.teamId > 0 && Input.Action == "deleteTeam")
            {
                _TeamDAO.DeleteByID(Input.teamId);
                TempData["Message"] = "Équipe supprimée avec succès.";
                return RedirectToPage("/Admin/AccueilAdmin");
            }

            if(Input.zoneId > 0 && Input.Action == "deleteZone")
            {
                _zoneStadeDAO.DeleteZoneStade(Input.zoneId);
                TempData["Message"] = "Zone supprimée avec succès.";
                return RedirectToPage("/Admin/AccueilAdmin");
            }
            if(Input.zoneId > 0 && Input.Action == "UpdateZone")
            {
                return RedirectToPage("/Admin/UpdateZone", new { id = Input.zoneId });
            }

            Zones = _zoneStadeDAO.GetAllZones();
            Competitions = _competitionDAO.GetAllCompetitions();
            Teams = _TeamDAO.GetAllTeams();
            return Page();
        }

    }
}
