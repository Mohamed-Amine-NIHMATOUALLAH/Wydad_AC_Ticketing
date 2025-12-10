using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Wydad_AC_Ticketing.Models;
namespace Wydad_AC_Ticketing.Pages
{
    public class signupModel : PageModel
    {
        private readonly IConfiguration _configuration;
        private readonly string _connectionString;

        public signupModel(IConfiguration configuration)
        {
            _configuration = configuration;
            _connectionString = _configuration.GetConnectionString("DefaultConnection");
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Le prénom est obligatoire")]
            public string Prenom { get; set; }

            [Required(ErrorMessage = "Le nom est obligatoire")]
            public string Nom { get; set; }

            [Required(ErrorMessage = "L'email est obligatoire")]
            [EmailAddress(ErrorMessage = "Format d'email invalide")]
            public string Email { get; set; }

            [Required(ErrorMessage = "Le téléphone est obligatoire")]
            public string Telephone { get; set; }

            [Required(ErrorMessage = "Le CIN est obligatoire")]
            public string CIN { get; set; }

            [Required(ErrorMessage = "La date de naissance est obligatoire")]
            public DateTime? DateNaissance { get; set; }

            [Required(ErrorMessage = "Le mot de passe est obligatoire")]
            [DataType(DataType.Password)]
            public string Password { get; set; }

            [Required(ErrorMessage = "La confirmation du mot de passe est obligatoire")]
            [DataType(DataType.Password)]
            [Compare("Password", ErrorMessage = "Les mots de passe ne correspondent pas")]
            public string ConfirmPassword { get; set; }

            // CHANGEMENT ICI : Enlever [Required]
            public bool AcceptTerms { get; set; }
        }

        public void OnGet()
        {
            Input = new InputModel();
        }

        public IActionResult OnPost()
        {
            // Vérifier manuellement AcceptTerms avant ModelState
            if (!Input.AcceptTerms)
            {
                ModelState.AddModelError("Input.AcceptTerms", "Vous devez accepter les conditions d'utilisation");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                // Créer un objet User avec les données du formulaire
                Wydad_AC_Ticketing.Models.User newUser = new Wydad_AC_Ticketing.Models.User(
                    Input.Prenom,
                    Input.Nom,
                    Input.Email,
                    Input.Telephone,
                    Input.CIN,
                    Input.DateNaissance.Value,
                    Input.Password
                );

                // Valider les données
                var (isValid, errors) = newUser.ValiderDonnees();
                if (!isValid)
                {
                    ErrorMessage = string.Join(", ", errors);
                    return Page();
                }

                // Vérifier si l'email existe déjà
                if (Wydad_AC_Ticketing.Models.User.EmailExiste(Input.Email, _connectionString))
                {
                    ErrorMessage = "Cet email est déjà utilisé";
                    return Page();
                }

                // Vérifier si le CIN existe déjà
                if (Wydad_AC_Ticketing.Models.User.CINExiste(Input.CIN, _connectionString))
                {
                    ErrorMessage = "Ce CIN est déjà utilisé";
                    return Page();
                }

                // Créer l'utilisateur dans la base de données
                if (newUser.Creer(_connectionString))
                {
                    TempData["SuccessMessage"] = "Votre compte a été créé avec succès ! Vous pouvez maintenant vous connecter.";
                    return RedirectToPage("/Account/Login");
                }
                else
                {
                    ErrorMessage = "Une erreur est survenue lors de la création du compte";
                    return Page();
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Une erreur est survenue : " + ex.Message;
                return Page();
            }
        }
    }
}