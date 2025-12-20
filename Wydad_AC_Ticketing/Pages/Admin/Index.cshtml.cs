using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;
using System.Data.SqlClient;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class IndexModel : PageModel
    {
        private readonly string _connectionString;
        private readonly MatchDAO _matchDAO;
        private readonly SubscriptionDAO _subscriptionDAO;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(
            IConfiguration config,
            MatchDAO matchDAO,
            SubscriptionDAO subscriptionDAO,
            ILogger<IndexModel> logger)
        {
            _connectionString = config.GetConnectionString("DefaultConnection") ?? "";
            _matchDAO = matchDAO;
            _subscriptionDAO = subscriptionDAO;
            _logger = logger;
        }

        public DashboardStats Stats { get; set; } = new DashboardStats();
        public List<Match> RecentMatches { get; set; } = new List<Match>();
        public List<UserSubscription> RecentSubscriptions { get; set; } = new List<UserSubscription>();

        public async Task OnGetAsync()
        {
            try
            {
                // Load stats
                await LoadStatsAsync();

                // Load recent matches
                var allMatches = _matchDAO.GetAllMatches();
                RecentMatches = allMatches
                    .Where(m => m.MatchDateTime > DateTime.Now)
                    .OrderBy(m => m.MatchDateTime)
                    .Take(5)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard data");
            }
        }

        private async Task LoadStatsAsync()
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();

                // Total matches
                string matchesQuery = "SELECT COUNT(*) FROM Match WHERE MatchDateTime > GETDATE()";
                using (var cmd = new SqlCommand(matchesQuery, conn))
                {
                    Stats.TotalMatches = (int)await cmd.ExecuteScalarAsync();
                }

                // Total active subscriptions
                string subsQuery = "SELECT COUNT(*) FROM UserSubscription WHERE Status = 'Active'";
                using (var cmd = new SqlCommand(subsQuery, conn))
                {
                    Stats.TotalSubscriptions = (int)await cmd.ExecuteScalarAsync();
                }

                // Total users
                string usersQuery = "SELECT COUNT(*) FROM Users";
                using (var cmd = new SqlCommand(usersQuery, conn))
                {
                    Stats.TotalUsers = (int)await cmd.ExecuteScalarAsync();
                }

                // Total revenue from active subscriptions
                string revenueQuery = "SELECT SUM(Price) FROM UserSubscription WHERE Status = 'Active'";
                using (var cmd = new SqlCommand(revenueQuery, conn))
                {
                    var result = await cmd.ExecuteScalarAsync();
                    Stats.TotalRevenue = result != DBNull.Value ? Convert.ToDecimal(result) : 0;
                }
            }
        }
    }

    public class DashboardStats
    {
        public int TotalMatches { get; set; }
        public int TotalSubscriptions { get; set; }
        public int TotalUsers { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}