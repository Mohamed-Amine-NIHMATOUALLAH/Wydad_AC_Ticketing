using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;
using System.Text.Json;

namespace Wydad_AC_Ticketing.Pages.User
{
    public class InvoiceModel : PageModel
    {
        private readonly MatchDAO _matchDAO;
        private readonly MatchZonePriceDAO _matchZonePriceDAO;
        private readonly UserDAO _userDAO;
        private readonly ILogger<InvoiceModel> _logger;

        public Match? Match { get; set; }
        public Models.User? CurrentUser { get; set; }
        public List<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();
        public decimal TotalAmount { get; set; }
        public int TotalTickets { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;

        [BindProperty]
        public int MatchId { get; set; }

        [BindProperty]
        public int UserId { get; set; }

        public InvoiceModel(IConfiguration config, ILogger<InvoiceModel> logger)
        {
            _matchDAO = new MatchDAO(config, null);
            _matchZonePriceDAO = new MatchZonePriceDAO(config, null);
            _userDAO = new UserDAO(config, null);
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
                var reservationMatchId = HttpContext.Session.GetInt32("ReservationMatchId");
                var reservationDetailsJson = HttpContext.Session.GetString("ReservationDetails");
                var reservationTotal = HttpContext.Session.GetString("ReservationTotal");

                _logger.LogInformation($"Session - MatchId: {reservationMatchId}, Details: {reservationDetailsJson?.Length ?? 0} chars");

                if (!reservationMatchId.HasValue || string.IsNullOrEmpty(reservationDetailsJson))
                {
                    TempData["Error"] = "Aucune réservation en cours. Veuillez recommencer.";
                    return RedirectToPage("/User/UserListeMatch");
                }

                MatchId = matchId;
                UserId = userId;

                // Charger le match
                Match = _matchDAO.GetMatchById(matchId);
                if (Match == null)
                {
                    TempData["Error"] = "Match introuvable";
                    return RedirectToPage("/User/UserListeMatch");
                }

                // Charger l'utilisateur
                CurrentUser = _userDAO.GetUserById(userId);
                if (CurrentUser == null)
                {
                    return RedirectToPage("/Account/Login");
                }

                // Désérialiser les détails de réservation
                var reservationDetails = JsonSerializer.Deserialize<List<ReservationDetail>>(reservationDetailsJson);

                if (reservationDetails == null || !reservationDetails.Any())
                {
                    _logger.LogError("Échec de la désérialisation ou liste vide");
                    TempData["Error"] = "Erreur lors de la récupération de la réservation";
                    return RedirectToPage("/User/UserListeMatch");
                }

                _logger.LogInformation($"Détails désérialisés: {reservationDetails.Count} zones");

                // Créer les items de facture
                foreach (var detail in reservationDetails)
                {
                    _logger.LogInformation($"Zone: {detail.ZoneName}, Qty: {detail.Quantity}, Prix: {detail.Price}");

                    InvoiceItems.Add(new InvoiceItem
                    {
                        ZoneId = detail.ZoneId,
                        ZoneName = detail.ZoneName,
                        Quantity = detail.Quantity,
                        UnitPrice = detail.Price,
                        TotalPrice = detail.Price * detail.Quantity
                    });

                    TotalTickets += detail.Quantity;
                }

                // Parser le total avec gestion d'erreur
                if (!string.IsNullOrEmpty(reservationTotal))
                {
                    if (decimal.TryParse(reservationTotal, out decimal parsedTotal))
                    {
                        TotalAmount = parsedTotal;
                    }
                    else
                    {
                        TotalAmount = InvoiceItems.Sum(i => i.TotalPrice);
                        _logger.LogWarning($"Impossible de parser le total: {reservationTotal}, recalculé: {TotalAmount}");
                    }
                }
                else
                {
                    TotalAmount = InvoiceItems.Sum(i => i.TotalPrice);
                }

                // Générer numéro de facture unique
                InvoiceNumber = $"WAC-{DateTime.Now:yyyyMMdd}-{userId}-{new Random().Next(1000, 9999)}";

                _logger.LogInformation($"Facture générée: {TotalTickets} tickets, {TotalAmount:F2} DH");

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement de la facture");
                TempData["Error"] = "Une erreur est survenue";
                return RedirectToPage("/User/UserListeMatch");
            }
        }

        public IActionResult OnPost(string paymentMethod)
        {
            try
            {
                // Vérifier la session
                var sessionUserId = HttpContext.Session.GetInt32("UserId");
                if (!sessionUserId.HasValue || sessionUserId.Value != UserId)
                {
                    return RedirectToPage("/Account/Login");
                }

                if (string.IsNullOrEmpty(paymentMethod))
                {
                    TempData["Error"] = "Veuillez sélectionner une méthode de paiement";
                    return OnGet(MatchId, UserId);
                }

                // Stocker la méthode de paiement
                HttpContext.Session.SetString("PaymentMethod", paymentMethod);

                _logger.LogInformation($"Méthode de paiement choisie: {paymentMethod}");

                // Rediriger vers la page de paiement
                return RedirectToPage("/User/Payment", new { matchId = MatchId, userId = UserId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du traitement du paiement");
                TempData["Error"] = "Une erreur est survenue";
                return OnGet(MatchId, UserId);
            }
        }
    }

    /// <summary>
    /// Item de facture pour l'affichage
    /// </summary>
    public class InvoiceItem
    {
        public int ZoneId { get; set; }
        public string ZoneName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
    }
}