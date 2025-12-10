using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data.SqlClient;

namespace Wydad_AC_Ticketing.Pages.User
{
    public class PaymentCancelModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<PaymentCancelModel> _logger;
        private readonly string _connectionString;

        public int BookingId { get; set; }

        public PaymentCancelModel(IConfiguration config, ILogger<PaymentCancelModel> logger)
        {
            _config = config;
            _logger = logger;
            _connectionString = config.GetConnectionString("DefaultConnection") ?? "";
        }

        public async Task<IActionResult> OnGetAsync(int bookingId)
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

                // Annuler le booking
                await CancelBooking(bookingId);

                _logger.LogInformation($"Paiement annulé pour le booking {bookingId}");

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans PaymentCancel");
                return RedirectToPage("/User/UserListeMatch");
            }
        }

        private async Task CancelBooking(int bookingId)
        {
            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    var sql = "UPDATE Booking SET Status = 'Cancelled' WHERE Id = @BookingId";
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@BookingId", bookingId);
                        await cmd.ExecuteNonQueryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erreur lors de l'annulation du booking {bookingId}");
            }
        }
    }
}
