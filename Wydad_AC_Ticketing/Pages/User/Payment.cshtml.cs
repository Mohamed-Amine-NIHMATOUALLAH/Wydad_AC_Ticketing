using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stripe;
using Stripe.Checkout;
using System.Text.Json;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages.User
{
    public class PaymentModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly BookingDAO _bookingDAO;
        private readonly MatchDAO _matchDAO;
        private readonly MatchZonePriceDAO _matchZonePriceDAO;
        private readonly ILogger<PaymentModel> _logger;

        public string PaymentMethod { get; set; } = string.Empty;
        public int MatchId { get; set; }
        public int UserId { get; set; }
        public int TotalTickets { get; set; }
        public decimal TotalAmount { get; set; }
        public string? ReservationCode { get; set; }
        public DateTime? PaymentDeadline { get; set; }

        public PaymentModel(
            IConfiguration config,
            BookingDAO bookingDAO,
            MatchDAO matchDAO,
            MatchZonePriceDAO matchZonePriceDAO,
            ILogger<PaymentModel> logger)
        {
            _config = config;
            _bookingDAO = bookingDAO;
            _matchDAO = matchDAO;
            _matchZonePriceDAO = matchZonePriceDAO;
            _logger = logger;
        }

        public IActionResult OnGet(int matchId, int userId)
        {
            try
            {
                // Vérifier la session
                var sessionUserId = HttpContext.Session.GetInt32("UserId");
                if (!sessionUserId.HasValue || sessionUserId.Value != userId)
                {
                    return RedirectToPage("/Account/Login");
                }

                // Récupérer les données de la session
                var paymentMethod = HttpContext.Session.GetString("PaymentMethod");
                var reservationDetailsJson = HttpContext.Session.GetString("ReservationDetails");
                var reservationTotal = HttpContext.Session.GetString("ReservationTotal");

                if (string.IsNullOrEmpty(paymentMethod) || string.IsNullOrEmpty(reservationDetailsJson))
                {
                    TempData["Error"] = "Session expirée. Veuillez recommencer.";
                    return RedirectToPage("/User/UserListeMatch");
                }

                MatchId = matchId;
                UserId = userId;
                PaymentMethod = paymentMethod;

                // Désérialiser les détails
                var reservationDetails = JsonSerializer.Deserialize<List<ReservationDetail>>(reservationDetailsJson);
                TotalTickets = reservationDetails?.Sum(r => r.Quantity) ?? 0;
                TotalAmount = decimal.Parse(reservationTotal ?? "0");

                _logger.LogInformation($"Page paiement: Method={PaymentMethod}, Total={TotalAmount} DH, Tickets={TotalTickets}");

                // Si ESPÈCES, créer la réservation immédiatement
                if (paymentMethod.ToLower() == "cash")
                {
                    var bookingId = CreateCashReservation(matchId, userId, reservationDetails!, TotalAmount);
                    if (bookingId > 0)
                    {
                        ReservationCode = $"WAC-{bookingId:D6}";
                        PaymentDeadline = DateTime.Now.AddHours(48);
                        _logger.LogInformation($"Réservation espèces créée: {ReservationCode}, {TotalTickets} tickets");
                    }
                    else
                    {
                        TempData["Error"] = "Erreur lors de la création de la réservation";
                        return RedirectToPage("/User/Invoice", new { matchId, userId });
                    }
                }

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans OnGet Payment");
                TempData["Error"] = "Une erreur est survenue";
                return RedirectToPage("/User/UserListeMatch");
            }
        }

        public IActionResult OnPostCreateStripeSession(int matchId, int userId)
        {
            try
            {
                // Vérifier la session
                var sessionUserId = HttpContext.Session.GetInt32("UserId");
                if (!sessionUserId.HasValue || sessionUserId.Value != userId)
                {
                    return RedirectToPage("/Account/Login");
                }

                // Récupérer les données
                var reservationDetailsJson = HttpContext.Session.GetString("ReservationDetails");
                var reservationTotal = HttpContext.Session.GetString("ReservationTotal");

                if (string.IsNullOrEmpty(reservationDetailsJson))
                {
                    return RedirectToPage("/User/UserListeMatch");
                }

                var reservationDetails = JsonSerializer.Deserialize<List<ReservationDetail>>(reservationDetailsJson);
                var totalAmount = decimal.Parse(reservationTotal ?? "0");

                // ? Créer d'abord le booking en statut "Pending" avec la NOUVELLE méthode
                var bookingId = CreatePendingBooking(matchId, userId, reservationDetails!, totalAmount);

                if (bookingId <= 0)
                {
                    TempData["Error"] = "Erreur lors de la création de la réservation";
                    return RedirectToPage("/User/Invoice", new { matchId, userId });
                }

                // Stocker le booking ID dans la session
                HttpContext.Session.SetInt32("PendingBookingId", bookingId);

                // Configurer Stripe
                StripeConfiguration.ApiKey = _config["Stripe:SecretKey"];

                // Créer les line items pour Stripe
                var lineItems = new List<SessionLineItemOptions>();
                foreach (var detail in reservationDetails!)
                {
                    lineItems.Add(new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            Currency = "mad",
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = $"Ticket - {detail.ZoneName}",
                                Description = $"Match #{matchId} - Quantité: {detail.Quantity}"
                            },
                            UnitAmount = (long)(detail.Price * 100)
                        },
                        Quantity = detail.Quantity
                    });
                }

                // Créer la session Stripe Checkout
                var options = new SessionCreateOptions
                {
                    PaymentMethodTypes = new List<string> { "card" },
                    LineItems = lineItems,
                    Mode = "payment",
                    SuccessUrl = $"{Request.Scheme}://{Request.Host}/User/PaymentSuccess?session_id={{CHECKOUT_SESSION_ID}}&bookingId={bookingId}",
                    CancelUrl = $"{Request.Scheme}://{Request.Host}/User/PaymentCancel?bookingId={bookingId}",
                    CustomerEmail = HttpContext.Session.GetString("UserEmail"),
                    Metadata = new Dictionary<string, string>
                    {
                        { "booking_id", bookingId.ToString() },
                        { "match_id", matchId.ToString() },
                        { "user_id", userId.ToString() }
                    }
                };

                var service = new SessionService();
                Session session = service.Create(options);

                _logger.LogInformation($"Session Stripe créée: {session.Id} pour booking {bookingId}");

                return Redirect(session.Url);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création de la session Stripe");
                TempData["Error"] = "Erreur lors de la création du paiement";
                return RedirectToPage("/User/Invoice", new { matchId, userId });
            }
        }

        // ? MÉTHODE CORRIGÉE - Utilise la nouvelle signature de CreateBooking
        private int CreatePendingBooking(int matchId, int userId, List<ReservationDetail> details, decimal totalAmount)
        {
            try
            {
                // Utiliser la nouvelle méthode qui accepte ReservationDetail avec quantités
                var bookingId = _bookingDAO.CreateBooking(userId, matchId, details, totalAmount);

                _logger.LogInformation($"Booking Pending créé: ID={bookingId}, {details.Sum(d => d.Quantity)} tickets");
                return bookingId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création du booking pending");
                return 0;
            }
        }

        // ? MÉTHODE CORRIGÉE - Utilise la nouvelle signature de CreateBooking
        private int CreateCashReservation(int matchId, int userId, List<ReservationDetail> details, decimal totalAmount)
        {
            try
            {
                // Utiliser la nouvelle méthode qui accepte ReservationDetail avec quantités
                var bookingId = _bookingDAO.CreateBooking(userId, matchId, details, totalAmount);

                _logger.LogInformation($"Réservation Cash créée: ID={bookingId}, {details.Sum(d => d.Quantity)} tickets");
                return bookingId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création de la réservation cash");
                return 0;
            }
        }
    }
}