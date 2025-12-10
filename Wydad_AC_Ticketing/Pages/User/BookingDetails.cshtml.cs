using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data.SqlClient;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages.User
{
    public class BookingDetailsModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<BookingDetailsModel> _logger;
        private readonly string _connectionString;

        public BookingDetailViewModel BookingDetail { get; set; } = new();
        public Models.User? CurrentUser { get; set; }

        public BookingDetailsModel(IConfiguration config, ILogger<BookingDetailsModel> logger)
        {
            _config = config;
            _logger = logger;
            _connectionString = config.GetConnectionString("DefaultConnection") ?? throw new ArgumentNullException("Connection string not found");
        }

        public async Task<IActionResult> OnGetAsync(int bookingId)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    TempData["Error"] = "Veuillez vous connecter pour accéder à cette page.";
                    return RedirectToPage("/Account/Login");
                }

                CurrentUser = await GetUserById(userId.Value);
                if (CurrentUser == null)
                {
                    TempData["Error"] = "Utilisateur introuvable.";
                    return RedirectToPage("/Account/Login");
                }

                BookingDetail = await GetBookingDetails(bookingId, userId.Value);

                if (BookingDetail == null)
                {
                    TempData["Error"] = "Réservation introuvable ou accès non autorisé.";
                    return RedirectToPage("/User/MyBookings");
                }

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans BookingDetails");
                TempData["Error"] = "Une erreur est survenue lors du chargement des détails.";
                return RedirectToPage("/User/MyBookings");
            }
        }

        private async Task<Models.User?> GetUserById(int userId)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"SELECT Id, Prenom, Nom, Email, Telephone, CIN 
                        FROM Users WHERE Id = @UserId";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@UserId", userId);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new Models.User
                {
                    Id = reader.GetInt32(0),
                    Prenom = reader.GetString(1),
                    Nom = reader.GetString(2),
                    Email = reader.GetString(3),
                    Telephone = reader.GetString(4),
                    CIN = reader.GetString(5)
                };
            }

            return null;
        }

        private async Task<BookingDetailViewModel?> GetBookingDetails(int bookingId, int userId)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            var sql = @"
                SELECT 
                    b.Id, b.BookingDate, b.TotalTickets, b.TotalPrice, b.Status,
                    m.MatchDateTime, m.MatchLocation,
                    th.Name AS HomeTeamName, th.ShortName AS HomeTeamShort, th.Logo AS HomeTeamLogo,
                    tv.Name AS VisitorTeamName, tv.ShortName AS VisitorTeamShort, tv.Logo AS VisitorTeamLogo,
                    c.name AS CompetitionName
                FROM Booking b
                INNER JOIN Match m ON b.MatchId = m.Id
                INNER JOIN Teams th ON m.TeamHomeId = th.Id
                INNER JOIN Teams tv ON m.TeamVisitorId = tv.Id
                INNER JOIN Competition c ON m.CompetitionId = c.Id
                WHERE b.Id = @BookingId AND b.UserId = @UserId";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@BookingId", bookingId);
            cmd.Parameters.AddWithValue("@UserId", userId);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var booking = new BookingDetailViewModel
                {
                    BookingId = reader.GetInt32(0),
                    BookingDate = reader.GetDateTime(1),
                    TotalTickets = reader.GetInt32(2),
                    TotalPrice = reader.GetDecimal(3),
                    Status = reader.GetString(4),
                    MatchDateTime = reader.GetDateTime(5),
                    MatchLocation = reader.GetString(6),
                    HomeTeamName = reader.GetString(7),
                    HomeTeamShort = reader.GetString(8),
                    HomeTeamLogo = reader.IsDBNull(9) ? null : (byte[]?)reader[9],
                    VisitorTeamName = reader.GetString(10),
                    VisitorTeamShort = reader.GetString(11),
                    VisitorTeamLogo = reader.IsDBNull(12) ? null : (byte[]?)reader[12],
                    CompetitionName = reader.GetString(13),
                    BookingReference = $"WAC-{reader.GetInt32(0):D6}"
                };

                reader.Close();
                booking.Tickets = await GetBookingTickets(conn, bookingId);

                return booking;
            }

            return null;
        }

        private async Task<List<TicketDetailViewModel>> GetBookingTickets(SqlConnection conn, int bookingId)
        {
            var tickets = new List<TicketDetailViewModel>();

            var sql = @"
                SELECT 
                    t.Reference, t.ReservationDate, t.Status,
                    z.Name AS ZoneName, z.type AS ZoneType, z.Capacity,
                    mzp.Price
                FROM Ticket t
                INNER JOIN MatchZonePrice mzp ON t.MatchZonePriceId = mzp.Id
                INNER JOIN ZoneStade z ON mzp.ZoneStadeId = z.Id
                WHERE t.BookingId = @BookingId
                ORDER BY z.Name, t.Reference";

            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@BookingId", bookingId);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tickets.Add(new TicketDetailViewModel
                {
                    Reference = reader.GetString(0),
                    ReservationDate = reader.GetDateTime(1),
                    Status = reader.GetString(2),
                    ZoneName = reader.GetString(3),
                    ZoneType = reader.GetString(4),
                    ZoneCapacity = reader.GetInt32(5),
                    Price = reader.GetDecimal(6)
                });
            }

            return tickets;
        }
    }

    // ViewModels
    public class BookingDetailViewModel
    {
        public int BookingId { get; set; }
        public string BookingReference { get; set; } = string.Empty;
        public DateTime BookingDate { get; set; }
        public int TotalTickets { get; set; }
        public decimal TotalPrice { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime MatchDateTime { get; set; }
        public string MatchLocation { get; set; } = string.Empty;
        public string HomeTeamName { get; set; } = string.Empty;
        public string HomeTeamShort { get; set; } = string.Empty;
        public byte[]? HomeTeamLogo { get; set; }
        public string VisitorTeamName { get; set; } = string.Empty;
        public string VisitorTeamShort { get; set; } = string.Empty;
        public byte[]? VisitorTeamLogo { get; set; }
        public string CompetitionName { get; set; } = string.Empty;
        public List<TicketDetailViewModel> Tickets { get; set; } = new();

        public string StatusText => Status switch
        {
            "Paid" => "Payé",
            "Pending" => "En attente",
            "Cancelled" => "Annulé",
            _ => Status
        };

        public bool CanDownload => Status == "Paid";
        public bool IsExpired => Status == "Pending" && DateTime.Now > BookingDate.AddHours(48);
    }

    public class TicketDetailViewModel
    {
        public string Reference { get; set; } = string.Empty;
        public DateTime ReservationDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ZoneName { get; set; } = string.Empty;
        public string ZoneType { get; set; } = string.Empty;
        public int ZoneCapacity { get; set; }
        public decimal Price { get; set; }
    }
}