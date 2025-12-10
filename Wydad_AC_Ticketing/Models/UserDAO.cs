using Dapper;
using Microsoft.Extensions.Logging;
using System.Data;
using System.Data.SqlClient;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.DATA  // OU .Models si c'est votre namespace
{
    public class UserDAO
    {
        private readonly string _connectionString;
        private readonly ILogger<UserDAO> _logger;

        public UserDAO(IConfiguration config, ILogger<UserDAO> logger = null)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                              ?? config.GetConnectionString("SqlServerConnection");
            _logger = logger;
        }

        // Constructeur alternatif
        public UserDAO(string connectionString)
        {
            _connectionString = connectionString;
        }

        // NOUVELLE FONCTION : Récupérer un utilisateur par ID (avec Dapper)
        // Renommée pour éviter le conflit avec User.GetById()
        public User GetUserById(int userId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var sql = @"
                        SELECT Id, Prenom, Nom, Email, Telephone, CIN, 
                               Date_Naissance, Password, Adresse, Photo_Profile, Is_Admin
                        FROM Users 
                        WHERE Id = @UserId";

                    return connection.QueryFirstOrDefault<User>(sql, new { UserId = userId });
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans GetUserById({userId})");
                return null;
            }
        }

        // Alternative sans Dapper
        public User GetUserByIdAlternative(int userId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var sql = @"
                        SELECT Id, Prenom, Nom, Email, Telephone, CIN, 
                               Date_Naissance, Password, Adresse, Photo_Profile, Is_Admin
                        FROM Users 
                        WHERE Id = @UserId";

                    using (var cmd = new SqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new User
                                {
                                    Id = reader.GetInt32("Id"),
                                    Prenom = reader["Prenom"] as string ?? string.Empty,
                                    Nom = reader["Nom"] as string ?? string.Empty,
                                    Email = reader["Email"] as string ?? string.Empty,
                                    Telephone = reader["Telephone"] as string ?? string.Empty,
                                    CIN = reader["CIN"] as string ?? string.Empty,
                                    Date_Naissance = reader.GetDateTime("Date_Naissance"),
                                    Password = reader["Password"] as string ?? string.Empty,
                                    Adresse = reader["Adresse"] as string ?? string.Empty,
                                    Photo_Profile = reader["Photo_Profile"] as byte[] ?? null,
                                    Is_Admin = reader.GetBoolean("Is_Admin")
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans GetUserByIdAlternative({userId})");
            }
            return null;
        }

        // Méthode pour authentifier un utilisateur
        public User AuthenticateUser(string email, string password)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var sql = @"
                        SELECT Id, Prenom, Nom, Email, Telephone, CIN, 
                               Date_Naissance, Password, Adresse, Photo_Profile, Is_Admin
                        FROM Users 
                        WHERE Email = @Email";

                    var user = connection.QueryFirstOrDefault<User>(sql, new { Email = email });

                    if (user != null && BCrypt.Net.BCrypt.Verify(password, user.Password))
                    {
                        return user;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans AuthenticateUser pour email: {email}");
            }
            return null;
        }

        // Créer un nouvel utilisateur
        public bool CreateUser(User user)
        {
            try
            {
                // Valider les données
                var validation = user.ValiderDonnees();
                if (!validation.IsValid)
                {
                    _logger?.LogError($"Validation échouée: {string.Join(", ", validation.Errors)}");
                    return false;
                }

                // Vérifier si l'email existe déjà
                if (User.EmailExiste(user.Email, _connectionString))
                {
                    _logger?.LogError($"Email déjà existant: {user.Email}");
                    return false;
                }

                // Vérifier si le CIN existe déjà
                if (User.CINExiste(user.CIN, _connectionString))
                {
                    _logger?.LogError($"CIN déjà existant: {user.CIN}");
                    return false;
                }

                // Hasher le mot de passe
                user.Password = BCrypt.Net.BCrypt.HashPassword(user.Password);

                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var sql = @"
                        INSERT INTO Users (Prenom, Nom, Email, Telephone, CIN, 
                                          Date_Naissance, Password, Adresse, Photo_Profile, Is_Admin)
                        VALUES (@Prenom, @Nom, @Email, @Telephone, @CIN, 
                                @Date_Naissance, @Password, @Adresse, @Photo_Profile, @Is_Admin);
                        SELECT CAST(SCOPE_IDENTITY() AS INT)";

                    user.Id = connection.ExecuteScalar<int>(sql, new
                    {
                        user.Prenom,
                        user.Nom,
                        Email = user.Email.ToLower().Trim(),
                        user.Telephone,
                        CIN = user.CIN.ToUpper().Trim(),
                        user.Date_Naissance,
                        user.Password,
                        user.Adresse,
                        user.Photo_Profile,
                        user.Is_Admin
                    });

                    return user.Id > 0;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur dans CreateUser");
                return false;
            }
        }

        // Mettre à jour un utilisateur
        public bool UpdateUser(User user)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var sql = @"
                        UPDATE Users 
                        SET Prenom = @Prenom, 
                            Nom = @Nom, 
                            Email = @Email, 
                            Telephone = @Telephone, 
                            CIN = @CIN,
                            Date_Naissance = @Date_Naissance,
                            Adresse = @Adresse,
                            Photo_Profile = @Photo_Profile
                        WHERE Id = @Id";

                    var rowsAffected = connection.Execute(sql, new
                    {
                        user.Id,
                        user.Prenom,
                        user.Nom,
                        Email = user.Email.ToLower().Trim(),
                        user.Telephone,
                        CIN = user.CIN.ToUpper().Trim(),
                        user.Date_Naissance,
                        user.Adresse,
                        user.Photo_Profile
                    });

                    return rowsAffected > 0;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans UpdateUser pour ID: {user.Id}");
                return false;
            }
        }

        // Mettre à jour le mot de passe
        public bool UpdatePassword(int userId, string newPassword)
        {
            try
            {
                var hashedPassword = BCrypt.Net.BCrypt.HashPassword(newPassword);

                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var sql = "UPDATE Users SET Password = @Password WHERE Id = @UserId";

                    var rowsAffected = connection.Execute(sql, new
                    {
                        Password = hashedPassword,
                        UserId = userId
                    });

                    return rowsAffected > 0;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans UpdatePassword pour ID: {userId}");
                return false;
            }
        }

        // Récupérer tous les utilisateurs
        public List<User> GetAllUsers()
        {
            var users = new List<User>();
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var sql = @"
                        SELECT Id, Prenom, Nom, Email, Telephone, CIN, 
                               Date_Naissance, Password, Adresse, Photo_Profile, Is_Admin
                        FROM Users 
                        ORDER BY Nom, Prenom";

                    users = connection.Query<User>(sql).ToList();
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur dans GetAllUsers");
            }
            return users;
        }

        // Vérifier si un email existe
        public bool EmailExists(string email)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var sql = "SELECT COUNT(1) FROM Users WHERE Email = @Email";

                    var count = connection.ExecuteScalar<int>(sql, new
                    {
                        Email = email.ToLower().Trim()
                    });

                    return count > 0;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans EmailExists pour email: {email}");
                return false;
            }
        }

        // Vérifier si un CIN existe
        public bool CINExists(string cin)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var sql = "SELECT COUNT(1) FROM Users WHERE CIN = @CIN";

                    var count = connection.ExecuteScalar<int>(sql, new
                    {
                        CIN = cin.ToUpper().Trim()
                    });

                    return count > 0;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans CINExists pour CIN: {cin}");
                return false;
            }
        }

        // Récupérer un utilisateur par email
        public User GetUserByEmail(string email)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var sql = @"
                        SELECT Id, Prenom, Nom, Email, Telephone, CIN, 
                               Date_Naissance, Password, Adresse, Photo_Profile, Is_Admin
                        FROM Users 
                        WHERE Email = @Email";

                    return connection.QueryFirstOrDefault<User>(sql, new
                    {
                        Email = email.ToLower().Trim()
                    });
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans GetUserByEmail pour email: {email}");
                return null;
            }
        }
    }
}