using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;
using Wydad_AC_Ticketing.Services;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class AddTeamModel : PageModel
    {
        private readonly TeamDAO _teamDAO;
        private readonly ILogger<AddTeamModel> _logger;

        public AddTeamModel(IConfiguration config, ILogger<AddTeamModel> logger)
        {
            _teamDAO = new TeamDAO(config);
            _logger = logger;
            Input = new InputModel();
            ErrorMessage = string.Empty;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        [BindProperty]
        [Required(ErrorMessage = "Please select a logo")]
        [Display(Name = "Team Logo")]
        public IFormFile? LogoFile { get; set; }

        [TempData]
        public string SuccessMessage { get; set; }

        public string ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Team name is required")]
            [StringLength(100, MinimumLength = 3, ErrorMessage = "Name must be between 3 and 100 characters")]
            [Display(Name = "Team Name")]
            public string Name { get; set; } = string.Empty;

            [Required(ErrorMessage = "Short name is required")]
            [StringLength(10, MinimumLength = 2, ErrorMessage = "Short name must be between 2 and 10 characters")]
            [Display(Name = "Short Name")]
            public string ShortName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Please select a country")]
            [Display(Name = "Country")]
            public string Country { get; set; } = string.Empty;

            [Required(ErrorMessage = "Please select a continent")]
            [Display(Name = "Continent")]
            public string Continent { get; set; } = string.Empty;
        }

        public void OnGet()
        {
            Input = new InputModel();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                // Validate file size and type
                if (LogoFile == null || LogoFile.Length == 0)
                {
                    ModelState.AddModelError("LogoFile", "Please select a logo file");
                    return Page();
                }

                // Validate file size (5MB max)
                const long maxFileSize = 5 * 1024 * 1024; // 5MB
                if (LogoFile.Length > maxFileSize)
                {
                    ModelState.AddModelError("LogoFile", "File size must be less than 5MB");
                    return Page();
                }

                // Validate file extension
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var fileExtension = Path.GetExtension(LogoFile.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(fileExtension))
                {
                    ModelState.AddModelError("LogoFile", "Only JPG, PNG, GIF, and WebP files are allowed");
                    return Page();
                }

                // Check if team name already exists
                if (_teamDAO.nameExists(Input.Name))
                {
                    ErrorMessage = $"A team with the name '{Input.Name}' already exists.";
                    return Page();
                }

                // Process logo file
                byte[] logoBytes;
                try
                {
                    logoBytes = await PhotoService.ProcessProfilePhotoAsync(LogoFile);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing logo file");
                    ModelState.AddModelError("LogoFile", $"Error processing image: {ex.Message}");
                    return Page();
                }

                // Create new team
                var newTeam = new Team(
                    Input.Name,
                    Input.ShortName,
                    Input.Country,
                    logoBytes,
                    Input.Continent
                );

                // Add team to database
                bool isAdded = _teamDAO.AddTeam(newTeam);

                if (isAdded)
                {
                    _logger.LogInformation("Team '{TeamName}' added successfully", Input.Name);
                    SuccessMessage = $"Team '{Input.Name}' has been added successfully!";
                    return RedirectToPage("/Admin/AccueilAdmin");
                }
                else
                {
                    ErrorMessage = "Failed to add team. Please try again.";
                    _logger.LogWarning("Failed to add team '{TeamName}'", Input.Name);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding team");
                ErrorMessage = $"An error occurred: {ex.Message}";
            }

            return Page();
        }
    }
}