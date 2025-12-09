using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Data.SqlClient;

namespace Wydad_AC_Ticketing.Models
{
    public class User
    {
        // Propriétés
        public int Id { get; set; }
        public string Prenom { get; set; }
        public string Nom { get; set; }
        public string Email { get; set; }
        public string Telephone { get; set; }
        public string CIN { get; set; }
        public DateTime Date_Naissance { get; set; }
        public string Password { get; set; }
        public string Adresse { get; set; }
        public byte[] Photo_Profile { get; set; }
        public bool Is_Admin { get; set; }

        // Constructeur vide
        public User() { }

        // Constructeur avec paramètres
        public User(string prenom, string nom, string email, string telephone, string cin, DateTime dateNaissance, string password)
        {
            Prenom = prenom;
            Nom = nom;
            Email = email;
            Telephone = telephone;
            CIN = cin;
            Date_Naissance = dateNaissance;
            Password = password;
            Is_Admin = false;
        }

        public User(string prenom, string nom, string email, string telephone, string cin, DateTime dateNaissance, string adresse, byte[] PhotoProfile)
        {
            Prenom = prenom;
            Nom = nom;
            Email = email;
            Telephone = telephone;
            CIN = cin;
            Date_Naissance = dateNaissance;
            Adresse = adresse;
            Photo_Profile = PhotoProfile;
        }

        // ===== MÉTHODES DE VALIDATION =====

        /// <summary>
        /// Valider l'âge minimum (13 ans)
        /// </summary>
        public bool ValiderAge()
        {
            int age = DateTime.Today.Year - Date_Naissance.Year;
            if (Date_Naissance.Date > DateTime.Today.AddYears(-age))
            {
                age--;
            }
            return age >= 13;
        }

        /// <summary>
        /// Valider le format du CIN
        /// </summary>
        public bool ValiderCIN()
        {
            if (string.IsNullOrWhiteSpace(CIN))
                return false;

            // CIN doit contenir entre 6 et 8 caractères
            if (CIN.Length < 6 || CIN.Length > 8)
                return false;

            // Vérifier que ce sont des caractères alphanumériques
            return CIN.All(c => char.IsLetterOrDigit(c));
        }

        /// <summary>
        /// Valider le format de l'email
        /// </summary>
        public bool ValiderEmail()
        {
            if (string.IsNullOrWhiteSpace(Email))
                return false;

            try
            {
                var addr = new System.Net.Mail.MailAddress(Email);
                return addr.Address == Email;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Valider le téléphone (format marocain)
        /// </summary>
        public bool ValiderTelephone()
        {
            if (string.IsNullOrWhiteSpace(Telephone))
                return false;

            // Enlever les espaces et les caractères spéciaux
            string tel = Telephone.Replace(" ", "").Replace("-", "").Replace("+", "");

            // Vérifier si commence par 212 (code Maroc) ou 0
            if (tel.StartsWith("212"))
            {
                tel = "0" + tel.Substring(3);
            }

            // Doit commencer par 0 et avoir 10 chiffres
            if (tel.Length != 10 || !tel.StartsWith("0") || !tel.All(char.IsDigit))
                return false;

            // Vérifier que c'est un numéro marocain valide (05, 06, ou 07)
            string prefix = tel.Substring(0, 2);
            return prefix == "05" || prefix == "06" || prefix == "07";
        }

        /// <summary>
        /// Valider toutes les données de l'utilisateur
        /// </summary>
        public (bool IsValid, List<string> Errors) ValiderDonnees()
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(Prenom))
                errors.Add("Le prénom est obligatoire");
            else if (Prenom.Length > 30)
                errors.Add("Le prénom ne peut pas dépasser 30 caractères");

            if (string.IsNullOrWhiteSpace(Nom))
                errors.Add("Le nom est obligatoire");
            else if (Nom.Length > 30)
                errors.Add("Le nom ne peut pas dépasser 30 caractères");

            if (!ValiderEmail())
                errors.Add("Format d'email invalide");

            if (!ValiderTelephone())
                errors.Add("Format de téléphone invalide");

            if (!ValiderCIN())
                errors.Add("Le CIN doit contenir entre 6 et 8 caractères alphanumériques");

            if (!ValiderAge())
                errors.Add("Vous devez avoir au moins 13 ans");

            if (string.IsNullOrWhiteSpace(Password))
                errors.Add("Le mot de passe est obligatoire");
            else if (Password.Length < 6)
                errors.Add("Le mot de passe doit contenir au moins 6 caractères");

            return (errors.Count == 0, errors);
        }

        // ===== MÉTHODES DE BASE DE DONNÉES =====

        /// <summary>
        /// Vérifier si l'email existe déjà dans la base de données
        /// </summary>
        public static bool EmailExiste(string email, string connectionString)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT COUNT(*) FROM Users WHERE Email = @Email";
                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        // Utilisation de paramètres typés pour plus de sécurité
                        cmd.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email.Trim().ToLower();
                        int count = (int)cmd.ExecuteScalar();
                        return count > 0;
                    }
                }
            }
            catch
            {
                throw new Exception("Erreur lors de la vérification de l'email");
            }
        }

        /// <summary>
        /// Vérifier si le CIN existe déjà dans la base de données
        /// </summary>
        public static bool CINExiste(string cin, string connectionString)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT COUNT(*) FROM Users WHERE CIN = @CIN";
                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.Add("@CIN", SqlDbType.VarChar, 8).Value = cin.Trim().ToUpper();
                        int count = (int)cmd.ExecuteScalar();
                        return count > 0;
                    }
                }
            }
            catch
            {
                throw new Exception("Erreur lors de la vérification du CIN");
            }
        }

        /// <summary>
        /// Mettre à jour le profil sans modifier le mot de passe
        /// </summary>
        public bool UpdateSansPassewd(string connectionString)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = @"
                        UPDATE Users SET
                            Prenom = @Prenom,
                            Nom = @Nom,
                            Email = @Email,
                            Telephone = @Telephone,
                            CIN = @CIN,
                            Date_Naissance = @DateNaissance,
                            Photo_Profile = @Photo_Profile,
                            Adresse = @Adresse
                        WHERE Id = @Id;
                    ";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        // Paramètres typés pour éviter les problèmes
                        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = Id;
                        cmd.Parameters.Add("@Prenom", SqlDbType.NVarChar, 30).Value = Prenom.Trim();
                        cmd.Parameters.Add("@Nom", SqlDbType.NVarChar, 30).Value = Nom.Trim();
                        cmd.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = Email.Trim().ToLower();
                        cmd.Parameters.Add("@Telephone", SqlDbType.VarChar, 15).Value = Telephone.Trim();
                        cmd.Parameters.Add("@CIN", SqlDbType.VarChar, 8).Value = CIN.Trim().ToUpper();
                        cmd.Parameters.Add("@DateNaissance", SqlDbType.Date).Value = Date_Naissance;

                        // Gestion des valeurs null pour Photo_Profile
                        if (Photo_Profile != null)
                            cmd.Parameters.Add("@Photo_Profile", SqlDbType.VarBinary, -1).Value = Photo_Profile;
                        else
                            cmd.Parameters.Add("@Photo_Profile", SqlDbType.VarBinary, -1).Value = DBNull.Value;

                        // Gestion des valeurs null pour Adresse
                        if (!string.IsNullOrWhiteSpace(Adresse))
                            cmd.Parameters.Add("@Adresse", SqlDbType.NVarChar, 255).Value = Adresse;
                        else
                            cmd.Parameters.Add("@Adresse", SqlDbType.NVarChar, 255).Value = DBNull.Value;

                        int rows = cmd.ExecuteNonQuery();
                        return rows > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erreur lors de la mise à jour du profil : " + ex.Message);
            }
        }

        /// <summary>
        /// Créer un nouvel utilisateur dans la base de données
        /// </summary>
        public bool Creer(string connectionString)
        {
            try
            {
                // Hasher le mot de passe
                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(Password);

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = @"
                        INSERT INTO Users (Prenom, Nom, Email, Telephone, CIN, Date_Naissance, Password, Is_Admin)
                        VALUES (@Prenom, @Nom, @Email, @Telephone, @CIN, @DateNaissance, @Password, @IsAdmin);
                        SELECT CAST(SCOPE_IDENTITY() as int);";

                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        // Paramètres typés
                        cmd.Parameters.Add("@Prenom", SqlDbType.NVarChar, 30).Value = Prenom.Trim();
                        cmd.Parameters.Add("@Nom", SqlDbType.NVarChar, 30).Value = Nom.Trim();
                        cmd.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = Email.Trim().ToLower();
                        cmd.Parameters.Add("@Telephone", SqlDbType.VarChar, 15).Value = Telephone.Trim();
                        cmd.Parameters.Add("@CIN", SqlDbType.VarChar, 8).Value = CIN.Trim().ToUpper();
                        cmd.Parameters.Add("@DateNaissance", SqlDbType.Date).Value = Date_Naissance;
                        cmd.Parameters.Add("@Password", SqlDbType.NVarChar, 255).Value = hashedPassword;
                        cmd.Parameters.Add("@IsAdmin", SqlDbType.Bit).Value = Is_Admin;

                        // Récupérer l'ID du nouvel utilisateur
                        Id = (int)cmd.ExecuteScalar();
                        return Id > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Erreur lors de la création de l'utilisateur: " + ex.Message);
            }
        }

        /// <summary>
        /// Récupérer un utilisateur par ID
        /// </summary>
        public static User GetById(int id, string connectionString)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT * FROM Users WHERE Id = @Id";
                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new User
                                {
                                    Id = reader.GetInt32(0),
                                    Prenom = reader.GetString(1),
                                    Nom = reader.GetString(2),
                                    Email = reader.GetString(3),
                                    Telephone = reader.GetString(4),
                                    CIN = reader.GetString(5),
                                    Date_Naissance = reader.GetDateTime(6),
                                    Password = reader.GetString(7),
                                    Adresse = reader.IsDBNull(8) ? null : reader.GetString(8),
                                    Photo_Profile = reader.IsDBNull(9) ? null : (byte[])reader[9],
                                    Is_Admin = reader.GetBoolean(10)
                                };
                            }
                        }
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("Erreur lors de la récupération de l'utilisateur: " + ex.Message);
            }
        }

        /// <summary>
        /// Récupérer un utilisateur par email
        /// </summary>
        public static User GetByEmail(string email, string connectionString)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT * FROM Users WHERE Email = @Email";
                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email.Trim().ToLower();
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new User
                                {
                                    Id = reader.GetInt32(0),
                                    Prenom = reader.GetString(1),
                                    Nom = reader.GetString(2),
                                    Email = reader.GetString(3),
                                    Telephone = reader.GetString(4),
                                    CIN = reader.GetString(5),
                                    Date_Naissance = reader.GetDateTime(6),
                                    Password = reader.GetString(7),
                                    Adresse = reader.IsDBNull(8) ? null : reader.GetString(8),
                                    Photo_Profile = reader.IsDBNull(9) ? null : (byte[])reader[9],
                                    Is_Admin = reader.GetBoolean(10)
                                };
                            }
                        }
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("Erreur lors de la récupération de l'utilisateur: " + ex.Message);
            }
        }

        /// <summary>
        /// Vérifier le mot de passe
        /// </summary>
        public bool VerifierMotDePasse(string password)
        {
            return BCrypt.Net.BCrypt.Verify(password, Password);
        }

        /// <summary>
        /// Obtenir le nom complet
        /// </summary>
        public string NomComplet()
        {
            return $"{Prenom} {Nom}";
        }

        // ===== NOUVELLES MÉTHODES ASYNCHRONES =====

        /// <summary>
        /// Version asynchrone de EmailExiste
        /// </summary>
        public static async Task<bool> EmailExisteAsync(string email, string connectionString)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    string query = "SELECT COUNT(*) FROM Users WHERE Email = @Email";
                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email.Trim().ToLower();
                        int count = (int)await cmd.ExecuteScalarAsync();
                        return count > 0;
                    }
                }
            }
            catch
            {
                throw new Exception("Erreur lors de la vérification de l'email");
            }
        }

        /// <summary>
        /// Version asynchrone de CINExiste
        /// </summary>
        public static async Task<bool> CINExisteAsync(string cin, string connectionString)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    string query = "SELECT COUNT(*) FROM Users WHERE CIN = @CIN";
                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.Add("@CIN", SqlDbType.VarChar, 8).Value = cin.Trim().ToUpper();
                        int count = (int)await cmd.ExecuteScalarAsync();
                        return count > 0;
                    }
                }
            }
            catch
            {
                throw new Exception("Erreur lors de la vérification du CIN");
            }
        }

        /// <summary>
        /// Version asynchrone de GetById
        /// </summary>
        public static async Task<User> GetByIdAsync(int id, string connectionString)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    string query = "SELECT * FROM Users WHERE Id = @Id";
                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                return new User
                                {
                                    Id = reader.GetInt32(0),
                                    Prenom = reader.GetString(1),
                                    Nom = reader.GetString(2),
                                    Email = reader.GetString(3),
                                    Telephone = reader.GetString(4),
                                    CIN = reader.GetString(5),
                                    Date_Naissance = reader.GetDateTime(6),
                                    Password = reader.GetString(7),
                                    Adresse = reader.IsDBNull(8) ? null : reader.GetString(8),
                                    Photo_Profile = reader.IsDBNull(9) ? null : (byte[])reader[9],
                                    Is_Admin = reader.GetBoolean(10)
                                };
                            }
                        }
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("Erreur lors de la récupération de l'utilisateur: " + ex.Message);
            }
        }
    }
}