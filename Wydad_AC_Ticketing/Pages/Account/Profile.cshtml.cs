using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using Wydad_AC_Ticketing.Models;
using Wydad_AC_Ticketing.Services;
using System.Text.Json;

namespace Wydad_AC_Ticketing.Pages.Account
{
    public class ProfileModel : PageModel
    {
        private readonly IConfiguration _configuration;
        private readonly string _connectionString;
        private readonly ILogger<ProfileModel> _logger;

        public ProfileModel(IConfiguration configuration, ILogger<ProfileModel> logger)
        {
            _configuration = configuration;
            _connectionString = _configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        public Wydad_AC_Ticketing.Models.User localUser { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        [BindProperty]
        public string CurrentTab { get; set; } = "informations";

        public string ErrorMessage { get; set; }
        public string SuccessMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Le prénom est obligatoire")]
            [StringLength(30, ErrorMessage = "Le prénom ne peut pas dépasser 30 caractères")]
            public string Prenom { get; set; } = string.Empty;

            [Required(ErrorMessage = "Le nom est obligatoire")]
            [StringLength(30, ErrorMessage = "Le nom ne peut pas dépasser 30 caractères")]
            public string Nom { get; set; } = string.Empty;

            [Required(ErrorMessage = "L'email est obligatoire")]
            [EmailAddress(ErrorMessage = "Format d'email invalide")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Le téléphone est obligatoire")]
            [RegularExpression(@"^(0[5-7][0-9]{8})$", ErrorMessage = "Format de téléphone marocain invalide (ex: 0612345678)")]
            public string Telephone { get; set; } = string.Empty;

            [Required(ErrorMessage = "Le CIN est obligatoire")]
            [StringLength(8, MinimumLength = 6, ErrorMessage = "Le CIN doit contenir entre 6 et 8 caractères")]
            [RegularExpression(@"^[A-Z0-9]+$", ErrorMessage = "Le CIN ne doit contenir que des lettres majuscules et des chiffres")]
            public string CIN { get; set; } = string.Empty;

            [Required(ErrorMessage = "La date de naissance est obligatoire")]
            [DataType(DataType.Date)]
            public DateTime? DateNaissance { get; set; }

            public string Adresse { get; set; } = string.Empty;
        }

        public IActionResult OnGet()
        {
            try
            {
                int? userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    return RedirectToPage("/Account/Login");
                }

                localUser = Wydad_AC_Ticketing.Models.User.GetById(userId.Value, _connectionString);

                if (localUser == null)
                {
                    ErrorMessage = "Utilisateur non trouvé";
                    return RedirectToPage("/Account/Login");
                }

                // Vérifier si on a des données préservées dans TempData
                if (TempData.ContainsKey("PreservedInput"))
                {
                    try
                    {
                        // Restaurer les données depuis TempData avec System.Text.Json
                        var preservedJson = TempData["PreservedInput"] as string;
                        if (!string.IsNullOrEmpty(preservedJson))
                        {
                            var preservedData = JsonSerializer.Deserialize<InputModel>(preservedJson);
                            if (preservedData != null)
                            {
                                Input = preservedData;
                            }
                            else
                            {
                                InitializeFormData();
                            }
                        }
                        else
                        {
                            InitializeFormData();
                        }
                    }
                    catch (JsonException ex)
                    {
                        _logger.LogWarning(ex, "Erreur lors de la désérialisation des données préservées");
                        InitializeFormData();
                    }
                }
                else
                {
                    // Initialiser depuis la base
                    InitializeFormData();
                }

                // Restaurer l'onglet actif
                if (TempData.ContainsKey("CurrentTab"))
                {
                    CurrentTab = TempData["CurrentTab"] as string ?? "informations";
                }

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement du profil utilisateur");
                ErrorMessage = "Une erreur est survenue lors du chargement de votre profil";
                return Page();
            }
        }

        public async Task<IActionResult> OnPostAsync(IFormFile PhotoFile, bool SupprimerPhoto = false)
        {
            try
            {
                // Vérifier la session
                int? userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    return RedirectToPage("/Account/Login");
                }

                // Récupérer l'utilisateur actuel
                localUser = Wydad_AC_Ticketing.Models.User.GetById(userId.Value, _connectionString);
                if (localUser == null)
                {
                    ErrorMessage = "Utilisateur non trouvé";
                    return RedirectToPage("/Account/Login");
                }

                // Sauvegarder les données actuelles dans TempData pour les préserver
                PreserveFormData();

                // Déterminer quel formulaire a été soumis
                if (CurrentTab == "photo")
                {
                    return await HandlePhotoUpdate(PhotoFile, SupprimerPhoto);
                }
                else
                {
                    return await HandleInfoUpdate();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la mise à jour du profil utilisateur");
                ErrorMessage = "Une erreur est survenue : " + ex.Message;
                return Page();
            }
        }

        private async Task<IActionResult> HandleInfoUpdate()
        {
            // Valider les champs requis de base
            var basicValidationErrors = ValidateBasicFields();
            if (basicValidationErrors.Any())
            {
                ErrorMessage = string.Join("; ", basicValidationErrors);
                return Page();
            }

            // Vérifier si l'email a changé et s'il existe déjà
            if (!string.Equals(Input.Email.Trim(), localUser.Email, StringComparison.OrdinalIgnoreCase))
            {
                if (Wydad_AC_Ticketing.Models.User.EmailExiste(Input.Email, _connectionString))
                {
                    ErrorMessage = "Cet email est déjà utilisé par un autre compte";
                    return Page();
                }
            }

            // Vérifier si le CIN a changé et s'il existe déjà
            if (!string.Equals(Input.CIN.Trim(), localUser.CIN, StringComparison.OrdinalIgnoreCase))
            {
                if (Wydad_AC_Ticketing.Models.User.CINExiste(Input.CIN, _connectionString))
                {
                    ErrorMessage = "Ce CIN est déjà utilisé par un autre compte";
                    return Page();
                }
            }

            // Valider les données métier
            var validationErrors = ValidateInputData();
            if (validationErrors.Any())
            {
                ErrorMessage = string.Join("; ", validationErrors);
                return Page();
            }

            // Mettre à jour les propriétés
            localUser.Prenom = Input.Prenom.Trim();
            localUser.Nom = Input.Nom.Trim();
            localUser.Email = Input.Email.Trim().ToLower();
            localUser.Telephone = Input.Telephone.Trim();
            localUser.CIN = Input.CIN.Trim().ToUpper();
            localUser.Date_Naissance = Input.DateNaissance ?? DateTime.Now.AddYears(-20);

            if (!string.IsNullOrWhiteSpace(Input.Adresse))
            {
                localUser.Adresse = Input.Adresse.Trim();
            }
            else
            {
                localUser.Adresse = null;
            }

            // Validation finale avec les méthodes User
            var finalValidationErrors = ValidateUserData(localUser);
            if (finalValidationErrors.Any())
            {
                ErrorMessage = string.Join("; ", finalValidationErrors);
                return Page();
            }

            // Sauvegarde
            if (localUser.UpdateSansPassewd(_connectionString))
            {
                SuccessMessage = "Vos informations ont été mises à jour avec succès !";
                _logger.LogInformation("Informations utilisateur {UserId} mises à jour avec succès", HttpContext.Session.GetInt32("UserId"));

                // Nettoyer les données préservées après un succès
                TempData.Remove("PreservedInput");
            }
            else
            {
                ErrorMessage = "Aucune modification n'a été effectuée";
            }

            return Page();
        }

        private async Task<IActionResult> HandlePhotoUpdate(IFormFile PhotoFile, bool SupprimerPhoto)
        {
            bool success = false;
            string message = "";

            // Gérer la suppression de la photo si demandée
            if (SupprimerPhoto)
            {
                localUser.Photo_Profile = null;
                if (localUser.UpdateSansPassewd(_connectionString))
                {
                    success = true;
                    message = "Votre photo de profil a été supprimée avec succès !";
                }
                else
                {
                    ErrorMessage = "Erreur lors de la suppression de la photo";
                }
            }
            // Gérer le téléchargement de la photo si présente
            else if (PhotoFile != null && PhotoFile.Length > 0)
            {
                try
                {
                    localUser.Photo_Profile = await PhotoService.ProcessProfilePhotoAsync(PhotoFile);

                    if (localUser.UpdateSansPassewd(_connectionString))
                    {
                        success = true;
                        message = "Votre photo de profil a été mise à jour avec succès !";
                        _logger.LogInformation("Photo de profil utilisateur {UserId} mise à jour avec succès", HttpContext.Session.GetInt32("UserId"));
                    }
                    else
                    {
                        ErrorMessage = "Erreur lors de la mise à jour de la photo";
                    }
                }
                catch (InvalidOperationException ex)
                {
                    ErrorMessage = ex.Message;
                }
                catch (Exception ex)
                {
                    ErrorMessage = "Une erreur est survenue lors du traitement de la photo : " + ex.Message;
                    _logger.LogError(ex, "Erreur lors du traitement de la photo utilisateur {UserId}", HttpContext.Session.GetInt32("UserId"));
                }
            }
            else
            {
                ErrorMessage = "Veuillez sélectionner une photo valide";
            }

            if (success)
            {
                SuccessMessage = message;
                // Nettoyer les données préservées après un succès
                TempData.Remove("PreservedInput");
            }

            return Page();
        }

        private void InitializeFormData()
        {
            // Initialiser depuis la base de données
            if (localUser != null)
            {
                Input.Prenom = localUser.Prenom ?? string.Empty;
                Input.Nom = localUser.Nom ?? string.Empty;
                Input.Email = localUser.Email ?? string.Empty;
                Input.Telephone = localUser.Telephone ?? string.Empty;
                Input.CIN = localUser.CIN ?? string.Empty;
                Input.DateNaissance = localUser.Date_Naissance;
                Input.Adresse = localUser.Adresse ?? string.Empty;
            }
        }

        private void PreserveFormData()
        {
            try
            {
                // Sauvegarder les données dans TempData pour les préserver entre les requêtes
                var inputJson = JsonSerializer.Serialize(Input);
                TempData["PreservedInput"] = inputJson;
                TempData["CurrentTab"] = CurrentTab;

                // Garder les données pour la prochaine requête
                TempData.Keep("PreservedInput");
                TempData.Keep("CurrentTab");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erreur lors de la sérialisation des données pour préservation");
            }
        }

        private List<string> ValidateBasicFields()
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(Input.Prenom))
                errors.Add("Le prénom est obligatoire");

            if (string.IsNullOrWhiteSpace(Input.Nom))
                errors.Add("Le nom est obligatoire");

            if (string.IsNullOrWhiteSpace(Input.Email))
                errors.Add("L'email est obligatoire");

            if (string.IsNullOrWhiteSpace(Input.Telephone))
                errors.Add("Le téléphone est obligatoire");

            if (string.IsNullOrWhiteSpace(Input.CIN))
                errors.Add("Le CIN est obligatoire");

            if (!Input.DateNaissance.HasValue)
                errors.Add("La date de naissance est obligatoire");

            return errors;
        }

        private List<string> ValidateInputData()
        {
            var errors = new List<string>();

            // Valider l'email
            if (!string.IsNullOrWhiteSpace(Input.Email))
            {
                try
                {
                    var addr = new System.Net.Mail.MailAddress(Input.Email);
                    if (addr.Address != Input.Email)
                        errors.Add("Format d'email invalide");
                }
                catch
                {
                    errors.Add("Format d'email invalide");
                }
            }

            // Valider le téléphone
            if (!string.IsNullOrWhiteSpace(Input.Telephone))
            {
                string tel = Input.Telephone.Replace(" ", "").Replace("-", "").Replace("+", "");
                if (tel.StartsWith("212"))
                {
                    tel = "0" + tel.Substring(3);
                }

                if (tel.Length != 10 || !tel.StartsWith("0") || !tel.All(char.IsDigit))
                {
                    errors.Add("Format de téléphone invalide");
                }
                else
                {
                    string prefix = tel.Substring(0, 2);
                    if (prefix != "05" && prefix != "06" && prefix != "07")
                    {
                        errors.Add("Le téléphone doit commencer par 05, 06 ou 07");
                    }
                }
            }

            // Valider le CIN
            if (!string.IsNullOrWhiteSpace(Input.CIN))
            {
                if (Input.CIN.Length < 6 || Input.CIN.Length > 8)
                {
                    errors.Add("Le CIN doit contenir entre 6 et 8 caractères");
                }
                else if (!Input.CIN.All(char.IsLetterOrDigit))
                {
                    errors.Add("Le CIN ne doit contenir que des lettres et chiffres");
                }
            }

            // Valider l'âge
            if (Input.DateNaissance.HasValue)
            {
                int age = DateTime.Today.Year - Input.DateNaissance.Value.Year;
                if (Input.DateNaissance.Value.Date > DateTime.Today.AddYears(-age))
                {
                    age--;
                }
                if (age < 13)
                {
                    errors.Add("Vous devez avoir au moins 13 ans");
                }
                if (age > 120)
                {
                    errors.Add("Date de naissance invalide");
                }
            }

            return errors;
        }

        private List<string> ValidateUserData(Wydad_AC_Ticketing.Models.User user)
        {
            var errors = new List<string>();

            if (user == null) return errors;

            if (!user.ValiderEmail())
                errors.Add("Format d'email invalide");

            if (!user.ValiderTelephone())
                errors.Add("Format de téléphone invalide");

            if (!user.ValiderCIN())
                errors.Add("Format de CIN invalide");

            if (!user.ValiderAge())
                errors.Add("Vous devez avoir au moins 13 ans");

            return errors;
        }
    }
}