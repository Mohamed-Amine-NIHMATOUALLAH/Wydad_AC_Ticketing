using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly IConfiguration _configuration;
        private readonly string _connectionString;

        public LoginModel(IConfiguration configuration)
        {
            _configuration = configuration;
            _connectionString = _configuration.GetConnectionString("DefaultConnection");
        }
        public void OnGet()
        {
            Input = new InputModel();
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "L'email est obligatoire")]
            [EmailAddress(ErrorMessage = "Format d'email invalide")]
            public string email { get; set; }

            [Required(ErrorMessage = "Le mot de passe est obligatoire")]
            [DataType(DataType.Password)]
            public string Password { get; set; }
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            Wydad_AC_Ticketing.Models.User localUser = Wydad_AC_Ticketing.Models.User.GetByEmail(Input.email, _connectionString);
            if (localUser == null || !localUser.VerifierMotDePasse(Input.Password))
            {
                ErrorMessage = "Email ou mot de passe incorrect";
                return Page();
            }

            HttpContext.Session.SetInt32("UserId", localUser.Id);
            HttpContext.Session.SetInt32("IsAdmin", localUser.Is_Admin ? 1 : 0);

            return RedirectToPage("/Accueil");
        }

    }
}
