using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stripe.Checkout;
using System.Data.SqlClient;

namespace Wydad_AC_Ticketing.Pages.User
{
    public class PaymentSuccessModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<PaymentSuccessModel> _logger;
        private readonly string _connectionString;

        public string BookingReference { get; set; } = string.Empty;
        public int BookingId { get; set; }
        public decimal AmountPaid { get; set; }

        public PaymentSuccessModel(IConfiguration config, ILogger<PaymentSuccessModel> logger)
        {
            _config = config;
            _logger = logger;
            _connectionString = config.GetConnectionString("DefaultConnection") ?? "";
        }

        public async Task<IActionResult> OnGetAsync(string session_id, int bookingId)
        {
            try
            {
                // Vérifier la session utilisateur
                var userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    return RedirectToPage("/Account/Login");
                }

                BookingId = bookingId;

                // Configurer Stripe
                Stripe.StripeConfiguration.ApiKey = _config["Stripe:SecretKey"];

                // Récupérer la session Stripe pour vérifier le paiement
                var service = new SessionService();
                var session = await service.GetAsync(session_id);

                if (session.PaymentStatus == "paid")
                {
                    // Mettre à jour le statut du booking à "Paid"
                    bool updated = await UpdateBookingStatus(bookingId, "Paid");

                    if (updated)
                    {
                        BookingReference = $"WAC-{bookingId:D6}";
                        AmountPaid = (decimal)(session.AmountTotal ?? 0) / 100; // Convertir centimes en DH

                        _logger.LogInformation($"Paiement réussi: Booking {bookingId}, Montant {AmountPaid} DH");

                        // Nettoyer la session
                        HttpContext.Session.Remove("ReservationDetails");
                        HttpContext.Session.Remove("ReservationTotal");
                        HttpContext.Session.Remove("PaymentMethod");
                        HttpContext.Session.Remove("PendingBookingId");

                        return RedirectToPage("/User/MyBookings");
                    }
                }

                TempData["Error"] = "Le paiement n'a pas pu être vérifié";
                return RedirectToPage("/User/UserListeMatch");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans PaymentSuccess");
                TempData["Error"] = "Une erreur est survenue";
                return RedirectToPage("/User/UserListeMatch");
            }
        }

        private async Task<bool> UpdateBookingStatus(int bookingId, string status)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = "UPDATE Booking SET Status = @Status WHERE Id = @BookingId";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Status", status);
                        cmd.Parameters.AddWithValue("@BookingId", bookingId);
                        int rows = await cmd.ExecuteNonQueryAsync();
                        return rows > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erreur lors de la mise à jour du booking {bookingId}");
                return false;
            }
        }
    }
}