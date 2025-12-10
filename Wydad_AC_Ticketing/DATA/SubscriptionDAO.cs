using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.DATA
{
    public class SubscriptionDAO
    {
        private readonly string _connectionString;
        private readonly ILogger<SubscriptionDAO> _logger;

        public SubscriptionDAO(IConfiguration config, ILogger<SubscriptionDAO> logger = null)
        {
            _connectionString = config.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        // ===== GESTION DES TYPES D'ABONNEMENTS =====

        public List<SubscriptionType> GetAllActiveTypes()
        {
            var types = new List<SubscriptionType>();
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT Id, Name, Category, DefaultPrice, Description, 
                               ZoneStadeId, IsActive, CreatedAt
                        FROM SubscriptionType
                        WHERE IsActive = 1
                        ORDER BY 
                            CASE Category 
                                WHEN 'PELOUSE' THEN 1 
                                WHEN 'TRIBUNE' THEN 2 
                                WHEN 'PREMIUM' THEN 3 
                                WHEN 'VIP' THEN 4 
                                WHEN 'VVIP' THEN 5 
                            END,
                            DefaultPrice";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            types.Add(new SubscriptionType
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                Category = reader.GetString(2),
                                DefaultPrice = reader.GetDecimal(3),
                                Description = reader.IsDBNull(4) ? null : reader.GetString(4),
                                ZoneStadeId = reader.IsDBNull(5) ? null : reader.GetInt32(5),
                                IsActive = reader.GetBoolean(6),
                                CreatedAt = reader.GetDateTime(7)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur dans GetAllActiveTypes");
            }
            return types;
        }

        public bool UpdateTypePrice(int typeId, decimal newPrice)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "UPDATE SubscriptionType SET DefaultPrice = @Price WHERE Id = @Id";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Price", newPrice);
                        cmd.Parameters.AddWithValue("@Id", typeId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans UpdateTypePrice pour ID: {typeId}");
                return false;
            }
        }

        // ===== GESTION DES SAISONS =====

        public SubscriptionSeason GetActiveSeason()
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT Id, Name, StartDate, EndDate, IsActive, 
                               TotalMatchesBotola, TotalMatchesCAF, CreatedAt
                        FROM SubscriptionSeason
                        WHERE IsActive = 1";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new SubscriptionSeason
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                StartDate = reader.GetDateTime(2),
                                EndDate = reader.GetDateTime(3),
                                IsActive = reader.GetBoolean(4),
                                TotalMatchesBotola = reader.GetInt32(5),
                                TotalMatchesCAF = reader.GetInt32(6),
                                CreatedAt = reader.GetDateTime(7)
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur dans GetActiveSeason");
            }
            return null;
        }

        // ===== GESTION DES OFFRES =====

        public List<SubscriptionOfferDTO> GetActiveOffers()
        {
            var offers = new List<SubscriptionOfferDTO>();
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            st.Id, st.Name, st.Category, st.Description,
                            ISNULL(sp.Price, st.DefaultPrice) as Price,
                            s.Id as SeasonId, s.Name as SeasonName
                        FROM SubscriptionType st
                        CROSS JOIN SubscriptionSeason s
                        LEFT JOIN SubscriptionPrice sp ON st.Id = sp.SubscriptionTypeId AND s.Id = sp.SeasonId
                        WHERE st.IsActive = 1 AND s.IsActive = 1
                        ORDER BY 
                            CASE st.Category 
                                WHEN 'PELOUSE' THEN 1 
                                WHEN 'TRIBUNE' THEN 2 
                                WHEN 'PREMIUM' THEN 3 
                                WHEN 'VIP' THEN 4 
                                WHEN 'VVIP' THEN 5 
                            END,
                            ISNULL(sp.Price, st.DefaultPrice)";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string name = reader.GetString(1);
                            offers.Add(new SubscriptionOfferDTO
                            {
                                TypeId = reader.GetInt32(0),
                                Name = name,
                                Category = reader.GetString(2),
                                Benefits = reader.GetString(3)?.Split('|').ToList() ?? new List<string>(),
                                Price = reader.GetDecimal(4),
                                SeasonId = reader.GetInt32(5),
                                SeasonName = reader.GetString(6),
                                ImagePath = GetImagePath(name)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur dans GetActiveOffers");
            }
            return offers;
        }

        private string GetImagePath(string name)
        {
            return name switch
            {
                "ZONE 4" => "carte_zone4.png",
                "ZONE 6" => "carte_zone6.png",
                "ZONE 2" => "carte_zone2.png",
                "PREMIUM" => "carte_PREMUIM.png",
                "VIP" => "carte_VIP.png",
                "VVIP" => "carte_VVIP.png",
                "VVIP + Parking" => "carte_VVIP+ Parking.png",
                _ => "default_card.png"
            };
        }

        // ===== GESTION DES ABONNEMENTS UTILISATEURS =====

        /// <summary>
        /// Créer un abonnement EN ATTENTE DE PAIEMENT
        /// </summary>
        public int CreateUserSubscription(SubscriptionOrderDTO order)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    // Vérifier si l'utilisateur a déjà un abonnement actif pour cette saison
                    string checkQuery = @"
                        SELECT COUNT(*)
                        FROM UserSubscription
                        WHERE UserId = @UserId 
                          AND SeasonId = @SeasonId 
                          AND Status IN ('Active', 'Pending')";

                    using (var checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@UserId", order.UserId);
                        checkCmd.Parameters.AddWithValue("@SeasonId", order.SeasonId);

                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0)
                        {
                            _logger?.LogWarning($"Utilisateur {order.UserId} a déjà un abonnement pour cette saison");
                            return -1; // Déjà abonné
                        }
                    }

                    // Récupérer la date d'expiration de la saison
                    DateTime expiryDate = DateTime.Now.AddYears(1);
                    string seasonQuery = "SELECT EndDate FROM SubscriptionSeason WHERE Id = @SeasonId";
                    using (var seasonCmd = new SqlCommand(seasonQuery, conn))
                    {
                        seasonCmd.Parameters.AddWithValue("@SeasonId", order.SeasonId);
                        var result = seasonCmd.ExecuteScalar();
                        if (result != null)
                        {
                            expiryDate = (DateTime)result;
                        }
                    }

                    // Générer le numéro de carte
                    string cardNumber = UserSubscription.GenerateCardNumber(order.UserId, order.SubscriptionTypeId);

                    // Insérer l'abonnement avec statut PENDING
                    string insertQuery = @"
                        INSERT INTO UserSubscription 
                        (UserId, SubscriptionTypeId, SeasonId, Price, CardNumber, ExpiryDate, Status)
                        VALUES 
                        (@UserId, @TypeId, @SeasonId, @Price, @CardNumber, @ExpiryDate, 'Pending');
                        SELECT CAST(SCOPE_IDENTITY() AS INT)";

                    using (var cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", order.UserId);
                        cmd.Parameters.AddWithValue("@TypeId", order.SubscriptionTypeId);
                        cmd.Parameters.AddWithValue("@SeasonId", order.SeasonId);
                        cmd.Parameters.AddWithValue("@Price", order.Price);
                        cmd.Parameters.AddWithValue("@CardNumber", cardNumber);
                        cmd.Parameters.AddWithValue("@ExpiryDate", expiryDate);

                        int subscriptionId = (int)cmd.ExecuteScalar();
                        _logger?.LogInformation($"Abonnement créé (PENDING): ID={subscriptionId}, Carte={cardNumber}");
                        return subscriptionId;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur dans CreateUserSubscription");
                return 0;
            }
        }

        /// <summary>
        /// Confirmer le paiement d'un abonnement
        /// </summary>
        public bool ConfirmSubscriptionPayment(int subscriptionId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        UPDATE UserSubscription 
                        SET Status = 'Active', 
                            PurchaseDate = GETDATE()
                        WHERE Id = @Id AND Status = 'Pending'";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", subscriptionId);
                        int rows = cmd.ExecuteNonQuery();

                        if (rows > 0)
                        {
                            _logger?.LogInformation($"Paiement confirmé pour l'abonnement {subscriptionId}");
                            return true;
                        }
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans ConfirmSubscriptionPayment pour ID: {subscriptionId}");
                return false;
            }
        }

        /// <summary>
        /// Récupérer les abonnements d'un utilisateur
        /// </summary>
        public List<UserSubscription> GetUserSubscriptions(int userId)
        {
            var subscriptions = new List<UserSubscription>();
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            us.Id, us.UserId, us.SubscriptionTypeId, us.SeasonId,
                            us.PurchaseDate, us.Price, us.Status, us.CardNumber, us.ExpiryDate, us.CreatedAt,
                            st.Name as TypeName, st.Category,
                            s.Name as SeasonName
                        FROM UserSubscription us
                        JOIN SubscriptionType st ON us.SubscriptionTypeId = st.Id
                        JOIN SubscriptionSeason s ON us.SeasonId = s.Id
                        WHERE us.UserId = @UserId
                        ORDER BY us.CreatedAt DESC";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                subscriptions.Add(new UserSubscription
                                {
                                    Id = reader.GetInt32(0),
                                    UserId = reader.GetInt32(1),
                                    SubscriptionTypeId = reader.GetInt32(2),
                                    SeasonId = reader.GetInt32(3),
                                    PurchaseDate = reader.GetDateTime(4),
                                    Price = reader.GetDecimal(5),
                                    Status = reader.GetString(6),
                                    CardNumber = reader.GetString(7),
                                    ExpiryDate = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
                                    CreatedAt = reader.GetDateTime(9),
                                    SubscriptionType = new SubscriptionType
                                    {
                                        Id = reader.GetInt32(2),
                                        Name = reader.GetString(10),
                                        Category = reader.GetString(11)
                                    },
                                    Season = new SubscriptionSeason
                                    {
                                        Id = reader.GetInt32(3),
                                        Name = reader.GetString(12)
                                    }
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans GetUserSubscriptions pour userId: {userId}");
            }
            return subscriptions;
        }

        /// <summary>
        /// Récupérer un abonnement par ID
        /// </summary>
        public UserSubscription GetSubscriptionById(int subscriptionId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            us.Id, us.UserId, us.SubscriptionTypeId, us.SeasonId,
                            us.PurchaseDate, us.Price, us.Status, us.CardNumber, us.ExpiryDate, us.CreatedAt,
                            st.Name as TypeName, st.Category, st.Description,
                            s.Name as SeasonName, s.EndDate
                        FROM UserSubscription us
                        JOIN SubscriptionType st ON us.SubscriptionTypeId = st.Id
                        JOIN SubscriptionSeason s ON us.SeasonId = s.Id
                        WHERE us.Id = @Id";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", subscriptionId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new UserSubscription
                                {
                                    Id = reader.GetInt32(0),
                                    UserId = reader.GetInt32(1),
                                    SubscriptionTypeId = reader.GetInt32(2),
                                    SeasonId = reader.GetInt32(3),
                                    PurchaseDate = reader.GetDateTime(4),
                                    Price = reader.GetDecimal(5),
                                    Status = reader.GetString(6),
                                    CardNumber = reader.GetString(7),
                                    ExpiryDate = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
                                    CreatedAt = reader.GetDateTime(9),
                                    SubscriptionType = new SubscriptionType
                                    {
                                        Id = reader.GetInt32(2),
                                        Name = reader.GetString(10),
                                        Category = reader.GetString(11),
                                        Description = reader.IsDBNull(12) ? null : reader.GetString(12)
                                    },
                                    Season = new SubscriptionSeason
                                    {
                                        Id = reader.GetInt32(3),
                                        Name = reader.GetString(13),
                                        EndDate = reader.GetDateTime(14)
                                    }
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans GetSubscriptionById: {subscriptionId}");
            }
            return null;
        }

        public bool HasValidSubscription(int userId, int seasonId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT COUNT(*)
                        FROM UserSubscription
                        WHERE UserId = @UserId 
                          AND SeasonId = @SeasonId
                          AND Status = 'Active'
                          AND (ExpiryDate IS NULL OR ExpiryDate >= GETDATE())";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@SeasonId", seasonId);
                        return (int)cmd.ExecuteScalar() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Erreur dans HasValidSubscription");
                return false;
            }
        }

        public bool CancelSubscription(int subscriptionId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"
                        UPDATE UserSubscription 
                        SET Status = 'Cancelled' 
                        WHERE Id = @Id AND Status IN ('Pending', 'Active')";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", subscriptionId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, $"Erreur dans CancelSubscription pour ID: {subscriptionId}");
                return false;
            }
        }
    }
}