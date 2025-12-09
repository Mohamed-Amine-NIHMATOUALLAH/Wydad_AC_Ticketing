
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stripe;
using Stripe.Checkout;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages.Payment
{
    public class SubscriptionSuccessModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<SubscriptionSuccessModel> _logger;
        private readonly SubscriptionDAO _subscriptionDAO;
        private readonly string _stripeSecretKey;

        public UserSubscription? Subscription { get; set; }
        public string SessionId { get; set; } = string.Empty;
        public bool PaymentSuccessful { get; set; }

        public SubscriptionSuccessModel(
            IConfiguration config,
            ILogger<SubscriptionSuccessModel> logger,
            SubscriptionDAO subscriptionDAO)
        {
            _config = config;
            _logger = logger;
            _subscriptionDAO = subscriptionDAO;
            _stripeSecretKey = config["Stripe:SecretKey"] ?? "";
        }

        public async Task<IActionResult> OnGetAsync(string session_id, int subscription_id)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    return RedirectToPage("/Login");
                }

                if (string.IsNullOrEmpty(session_id))
                {
                    TempData["Error"] = "Session de paiement invalide";
                    return RedirectToPage("/User/MyBookings");
                }

                SessionId = session_id;
                StripeConfiguration.ApiKey = _stripeSecretKey;

                // Récupérer la session Stripe
                var service = new SessionService();
                var session = await service.GetAsync(session_id);

                if (session.PaymentStatus == "paid")
                {
                    // Activer l'abonnement
                    bool success = _subscriptionDAO.ConfirmSubscriptionPayment(subscription_id);

                    if (success)
                    {
                        PaymentSuccessful = true;
                        Subscription = _subscriptionDAO.GetSubscriptionById(subscription_id);

                        _logger.LogInformation($"✅ Paiement confirmé pour l'abonnement {subscription_id}");

                        TempData["Success"] = "Paiement réussi ! Votre abonnement est maintenant actif.";
                    }
                    else
                    {
                        _logger.LogError($"❌ Échec de l'activation de l'abonnement {subscription_id}");
                        TempData["Error"] = "Erreur lors de l'activation. Contactez le support.";
                    }
                }
                else
                {
                    PaymentSuccessful = false;
                    _logger.LogWarning($"⚠️ Paiement non confirmé. Statut: {session.PaymentStatus}");
                    TempData["Warning"] = "Le paiement n'a pas encore été confirmé.";
                }

                return Page();
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "❌ Erreur Stripe lors de la vérification");
                TempData["Error"] = "Erreur lors de la vérification du paiement";
                return RedirectToPage("/User/MyBookings");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors du traitement du succès");
                TempData["Error"] = "Une erreur est survenue";
                return RedirectToPage("/User/MyBookings");
            }
        }
    }
}
