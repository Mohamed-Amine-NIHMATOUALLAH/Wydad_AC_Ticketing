
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages.Payment
{
    public class SubscriptionCancelModel : PageModel
    {
        private readonly ILogger<SubscriptionCancelModel> _logger;
        private readonly SubscriptionDAO _subscriptionDAO;

        public UserSubscription? Subscription { get; set; }

        public SubscriptionCancelModel(
            ILogger<SubscriptionCancelModel> logger,
            SubscriptionDAO subscriptionDAO)
        {
            _logger = logger;
            _subscriptionDAO = subscriptionDAO;
        }

        public IActionResult OnGet(int subscription_id)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    return RedirectToPage("/Login");
                }

                Subscription = _subscriptionDAO.GetSubscriptionById(subscription_id);

                if (Subscription != null && Subscription.UserId == userId.Value)
                {
                    _logger.LogInformation($"⚠️ Paiement annulé pour l'abonnement {subscription_id}");
                    TempData["Warning"] = "Paiement annulé. Votre abonnement reste en attente de paiement.";
                }

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur lors de l'annulation");
                TempData["Error"] = "Une erreur est survenue";
                return RedirectToPage("/User/MyBookings");
            }
        }
    }
}