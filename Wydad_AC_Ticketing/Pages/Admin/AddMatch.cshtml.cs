using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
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
        private readonly ILogger<AddMatchModel> _logger;

        public List<Competition> Competitions { get; set; } = new List<Competition>();
        public List<Team> Teams { get; set; } = new List<Team>();

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        [BindProperty]
        [Display(Name = "Photo du match")]
        public IFormFile? LogoFile { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public AddMatchModel(
            IConfiguration config,
            ILogger<AddMatchModel> logger = null)
        {
            _matchDAO = new MatchDAO(config);
            _competitionDAO = new CompetitionDAO(config);
            _teamDAO = new TeamDAO(config);
            _logger = logger;
        }

        public class InputModel
        {
            [Required(ErrorMessage = "L'équipe domicile est requise")]
            [Display(Name = "Équipe domicile")]
            public int TeamHomeId { get; set; }

            [Required(ErrorMessage = "L'équipe visiteuse est requise")]
            [Display(Name = "Équipe visiteuse")]
            public int TeamVisitorId { get; set; }

            [Required(ErrorMessage = "La date et l'heure sont requises")]
            [Display(Name = "Date et heure du match")]
            [DataType(DataType.DateTime)]
            public DateTime MatchDateTime { get; set; }

            [Required(ErrorMessage = "Le lieu du match est requis")]
            [Display(Name = "Lieu du match")]
            public string MatchLocation { get; set; } = string.Empty;

            [Required(ErrorMessage = "La compétition est requise")]
            [Display(Name = "Compétition")]
            public int CompetitionId { get; set; }
        }

        public void OnGet()
        {
            LoadData();
            // Set default date to tomorrow at 20:00
            Input.MatchDateTime = DateTime.Today.AddDays(1).AddHours(20);
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                LoadData();
                return Page();
            }

            try
            {
                // Validate that teams are different
                if (Input.TeamHomeId == Input.TeamVisitorId)
                {
                    ModelState.AddModelError(string.Empty, "L'équipe domicile et l'équipe visiteuse doivent être différentes.");
                    LoadData();
                    return Page();
                }

                // Validate date is in the future
                if (Input.MatchDateTime <= DateTime.Now)
                {
                    ModelState.AddModelError(string.Empty, "La date du match doit être dans le futur.");
                    LoadData();
                    return Page();
                }

                // Process match photo if provided
                byte[]? logoData = null;
                if (LogoFile != null && LogoFile.Length > 0)
                {
                    try
                    {
                        // Validate file size
                        const long maxFileSize = 5 * 1024 * 1024; // 5MB
                        if (LogoFile.Length > maxFileSize)
                        {
                            ModelState.AddModelError("LogoFile", "Le fichier est trop volumineux. Taille maximum: 5MB.");
                            LoadData();
                            return Page();
                        }

                        // Validate file type
                        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                        var fileExtension = Path.GetExtension(LogoFile.FileName).ToLowerInvariant();
                        if (!allowedExtensions.Contains(fileExtension))
                        {
                            ModelState.AddModelError("LogoFile", "Format de fichier non supporté. Formats acceptés: JPG, PNG, GIF.");
                            LoadData();
                            return Page();
                        }

                        logoData = await PhotoService.ProcessProfilePhotoAsync(LogoFile);
                        _logger?.LogInformation("Photo traitée pour le match");
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogError(ex, "Erreur lors du traitement de la photo du match");
                        ModelState.AddModelError("LogoFile", "Erreur lors du traitement de la photo. Veuillez réessayer avec un autre fichier.");
                        LoadData();
                        return Page();
                    }
                }

                // Get full objects
                var teamHome = _teamDAO.GetByID(Input.TeamHomeId);
                var teamVisitor = _teamDAO.GetByID(Input.TeamVisitorId);
                var competition = _competitionDAO.GetByID(Input.CompetitionId);

                if (teamHome == null || teamVisitor == null || competition == null)
                {
                    ModelState.AddModelError(string.Empty, "Équipe ou compétition sélectionnée invalide.");
                    LoadData();
                    return Page();
                }

                // Check if match already exists
                var existingMatch = _matchDAO.matchExists(teamHome, teamVisitor);
                if (existingMatch)
                {
                    ModelState.AddModelError(string.Empty, "Un match entre ces équipes existe déjà.");
                    LoadData();
                    return Page();
                }

                // Create new match
                var newMatch = new Match
                {
                    TeamHome = teamHome,
                    TeamVisitor = teamVisitor,
                    MatchDateTime = Input.MatchDateTime,
                    MatchLocation = Input.MatchLocation,
                    Competition = competition,
                    Photo = logoData
                };

                // Add match to database
                bool isAdded = _matchDAO.AddMatch(newMatch);

                if (isAdded)
                {
                    SuccessMessage = $"Match '{teamHome.ShortName} vs {teamVisitor.ShortName}' ajouté avec succès !";
                    _logger?.LogInformation("Match ajouté: {HomeTeam} vs {AwayTeam} le {DateTime}",
                        teamHome.Name, teamVisitor.Name, Input.MatchDateTime);

                    return RedirectToPage("/Admin/ListeMatch");
                }
                else
                {
                    ErrorMessage = "Erreur lors de l'ajout du match. Veuillez réessayer.";
                    _logger?.LogError("Échec de l'ajout du match: {HomeTeam} vs {AwayTeam}",
                        teamHome.Name, teamVisitor.Name);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur lors de l'ajout du match");
                ErrorMessage = $"Une erreur s'est produite: {ex.Message}";
            }

            LoadData();
            return Page();
        }

        private void LoadData()
        {
            Competitions = _competitionDAO.GetAllCompetitions();
            Teams = _teamDAO.GetAllTeams();

            // Sort teams alphabetically
            Teams = Teams.OrderBy(t => t.Name).ToList();
        }
    }
}