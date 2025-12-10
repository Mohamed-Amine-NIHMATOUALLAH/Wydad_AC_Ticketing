using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;
using System.Data.SqlClient;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class AllSubscriptionsModel : PageModel
    {
        private readonly SubscriptionDAO _subscriptionDAO;
        private readonly string _connectionString;
        private readonly ILogger<AllSubscriptionsModel> _logger;

        public AllSubscriptionsModel(
            SubscriptionDAO subscriptionDAO,
            IConfiguration config,
            ILogger<AllSubscriptionsModel> logger)
        {
            _subscriptionDAO = subscriptionDAO;
            _connectionString = config.GetConnectionString("DefaultConnection") ?? "";
            _logger = logger;
        }

        public class SubscriptionWithUserInfo
        {
            public int SubscriptionId { get; set; }
            public string SubscriptionReference { get; set; } = string.Empty;
            public string CardNumber { get; set; } = string.Empty;
            public decimal Price { get; set; }
            public string Status { get; set; } = string.Empty;
            public DateTime CreatedAt { get; set; }
            public DateTime PurchaseDate { get; set; }
            public DateTime? ExpiryDate { get; set; }
            public string TypeName { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string SeasonName { get; set; } = string.Empty;
            public int UserId { get; set; }
            public string UserName { get; set; } = string.Empty;
            public string UserEmail { get; set; } = string.Empty;
            public string UserPhone { get; set; } = string.Empty;
            public string UserCIN { get; set; } = string.Empty;
        }

        public List<SubscriptionWithUserInfo> AllSubscriptions { get; set; } = new List<SubscriptionWithUserInfo>();
        public SubscriptionSeason? ActiveSeason { get; set; }

        // Statistiques
        public int TotalActiveSubscriptions { get; set; }
        public int TotalPendingSubscriptions { get; set; }
        public int TotalCancelledSubscriptions { get; set; }
        public decimal TotalRevenue { get; set; }
        public Dictionary<string, int> SubscriptionsByCategory { get; set; } = new Dictionary<string, int>();

        // Pagination
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalPages { get; set; }
        public int TotalSubscriptions { get; set; }

        // Filtres
        public string? StatusFilter { get; set; }
        public string? CategoryFilter { get; set; }
        public string? SearchTerm { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync(
            int page = 1,
            string? status = null,
            string? category = null,
            string? search = null)
        {
            // Vérifier si c'est un admin
            var isAdmin = HttpContext.Session.GetInt32("IsAdmin");
            if (!isAdmin.HasValue || isAdmin.Value != 1)
            {
                return RedirectToPage("/Login");
            }

            CurrentPage = Math.Max(1, page);
            StatusFilter = status;
            CategoryFilter = category;
            SearchTerm = search;

            await LoadDataAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostActivateSubscriptionAsync(int subscriptionId)
        {
            try
            {
                bool success = _subscriptionDAO.ConfirmSubscriptionPayment(subscriptionId);
                if (success)
                {
                    SuccessMessage = "Abonnement activé avec succès";
                    _logger.LogInformation($"Admin a activé l'abonnement {subscriptionId}");
                }
                else
                {
                    ErrorMessage = "Erreur lors de l'activation de l'abonnement";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erreur lors de l'activation de l'abonnement {subscriptionId}");
                ErrorMessage = "Erreur lors de l'activation";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostCancelSubscriptionAsync(int subscriptionId)
        {
            try
            {
                bool success = _subscriptionDAO.CancelSubscription(subscriptionId);
                if (success)
                {
                    SuccessMessage = "Abonnement annulé avec succès";
                    _logger.LogInformation($"Admin a annulé l'abonnement {subscriptionId}");
                }
                else
                {
                    ErrorMessage = "Erreur lors de l'annulation de l'abonnement";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erreur lors de l'annulation de l'abonnement {subscriptionId}");
                ErrorMessage = "Erreur lors de l'annulation";
            }

            return RedirectToPage();
        }

        private async Task LoadDataAsync()
        {
            ActiveSeason = _subscriptionDAO.GetActiveSeason();
            AllSubscriptions = new List<SubscriptionWithUserInfo>();

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    // Construire la requête avec filtres
                    var whereConditions = new List<string>();
                    var parameters = new List<SqlParameter>();

                    if (!string.IsNullOrWhiteSpace(StatusFilter))
                    {
                        whereConditions.Add("us.Status = @Status");
                        parameters.Add(new SqlParameter("@Status", StatusFilter));
                    }

                    if (!string.IsNullOrWhiteSpace(CategoryFilter))
                    {
                        whereConditions.Add("st.Category = @Category");
                        parameters.Add(new SqlParameter("@Category", CategoryFilter));
                    }

                    if (!string.IsNullOrWhiteSpace(SearchTerm))
                    {
                        whereConditions.Add("(u.Email LIKE @Search OR u.CIN LIKE @Search OR u.Prenom LIKE @Search OR u.Nom LIKE @Search)");
                        parameters.Add(new SqlParameter("@Search", $"%{SearchTerm}%"));
                    }

                    string whereClause = whereConditions.Count > 0
                        ? "WHERE " + string.Join(" AND ", whereConditions)
                        : "";

                    // Compter le total
                    string countQuery = $@"
                        SELECT COUNT(*)
                        FROM UserSubscription us
                        JOIN SubscriptionType st ON us.SubscriptionTypeId = st.Id
                        JOIN SubscriptionSeason s ON us.SeasonId = s.Id
                        JOIN Users u ON us.UserId = u.Id
                        {whereClause}";

                    using (var countCmd = new SqlCommand(countQuery, conn))
                    {
                        countCmd.Parameters.AddRange(parameters.ToArray());
                        TotalSubscriptions = (int)await countCmd.ExecuteScalarAsync();
                        TotalPages = (int)Math.Ceiling(TotalSubscriptions / (double)PageSize);
                    }

                    // Récupérer les données paginées
                    int offset = (CurrentPage - 1) * PageSize;
                    string query = $@"
                        SELECT 
                            us.Id, us.CardNumber, us.Price, us.Status, us.CreatedAt, us.PurchaseDate, us.ExpiryDate,
                            st.Name as TypeName, st.Category,
                            s.Name as SeasonName,
                            u.Id as UserId, u.Prenom, u.Nom, u.Email, u.Telephone, u.CIN
                        FROM UserSubscription us
                        JOIN SubscriptionType st ON us.SubscriptionTypeId = st.Id
                        JOIN SubscriptionSeason s ON us.SeasonId = s.Id
                        JOIN Users u ON us.UserId = u.Id
                        {whereClause}
                        ORDER BY us.CreatedAt DESC
                        OFFSET @Offset ROWS
                        FETCH NEXT @PageSize ROWS ONLY";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddRange(parameters.ToArray());
                        cmd.Parameters.Add(new SqlParameter("@Offset", offset));
                        cmd.Parameters.Add(new SqlParameter("@PageSize", PageSize));

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var sub = new SubscriptionWithUserInfo
                                {
                                    SubscriptionId = reader.GetInt32(0),
                                    CardNumber = reader.GetString(1),
                                    Price = reader.GetDecimal(2),
                                    Status = reader.GetString(3),
                                    CreatedAt = reader.GetDateTime(4),
                                    PurchaseDate = reader.GetDateTime(5),
                                    ExpiryDate = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                                    TypeName = reader.GetString(7),
                                    Category = reader.GetString(8),
                                    SeasonName = reader.GetString(9),
                                    UserId = reader.GetInt32(10),
                                    UserName = $"{reader.GetString(11)} {reader.GetString(12)}",
                                    UserEmail = reader.GetString(13),
                                    UserPhone = reader.GetString(14),
                                    UserCIN = reader.GetString(15),
                                    SubscriptionReference = $"WAC-S{reader.GetInt32(0):D6}"
                                };
                                AllSubscriptions.Add(sub);
                            }
                        }
                    }
                }

                // Calculer les statistiques
                await CalculateStatisticsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement des abonnements");
            }
        }

        private async Task CalculateStatisticsAsync()
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    string statsQuery = @"
                        SELECT 
                            Status,
                            COUNT(*) as Count,
                            SUM(CASE WHEN Status = 'Active' THEN Price ELSE 0 END) as Revenue
                        FROM UserSubscription
                        GROUP BY Status";

                    using (var cmd = new SqlCommand(statsQuery, conn))
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            string status = reader.GetString(0);
                            int count = reader.GetInt32(1);

                            switch (status)
                            {
                                case "Active":
                                    TotalActiveSubscriptions = count;
                                    TotalRevenue = reader.GetDecimal(2);
                                    break;
                                case "Pending":
                                    TotalPendingSubscriptions = count;
                                    break;
                                case "Cancelled":
                                    TotalCancelledSubscriptions = count;
                                    break;
                            }
                        }
                    }

                    // Statistiques par catégorie
                    string categoryQuery = @"
                        SELECT st.Category, COUNT(*) as Count
                        FROM UserSubscription us
                        JOIN SubscriptionType st ON us.SubscriptionTypeId = st.Id
                        WHERE us.Status = 'Active'
                        GROUP BY st.Category";

                    using (var cmd = new SqlCommand(categoryQuery, conn))
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            string category = reader.GetString(0);
                            int count = reader.GetInt32(1);
                            SubscriptionsByCategory[category] = count;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du calcul des statistiques");
            }
        }
    }
}