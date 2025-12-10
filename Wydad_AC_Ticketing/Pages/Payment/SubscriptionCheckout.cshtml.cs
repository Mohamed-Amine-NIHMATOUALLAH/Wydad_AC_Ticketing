using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Stripe;
using Stripe.Checkout;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages.Payment
{
    public class SubscriptionCheckoutModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<SubscriptionCheckoutModel> _logger;
        private readonly SubscriptionDAO _subscriptionDAO;
        private readonly string _stripeSecretKey;

        public UserSubscription? Subscription { get; set; }
        public string StripePublishableKey { get; set; } = string.Empty;

        public SubscriptionCheckoutModel(
            IConfiguration config,
            ILogger<SubscriptionCheckoutModel> logger,
            SubscriptionDAO subscriptionDAO)
        {
            _config = config;
            _logger = logger;
            _subscriptionDAO = subscriptionDAO;

            _stripeSecretKey = config["Stripe:SecretKey"] ?? "";
            StripePublishableKey = config["Stripe:PublishableKey"] ?? "";

            if (string.IsNullOrEmpty(_stripeSecretKey))
            {
                _logger.LogError("⚠️ Clé Stripe SecretKey non configurée");
            }
            if (string.IsNullOrEmpty(StripePublishableKey))
            {
                _logger.LogError("⚠️ Clé Stripe PublishableKey non configurée");
            }
        }

        public async Task<IActionResult> OnGetAsync(int subscriptionId)
        {
            try
            {
                _logger.LogInformation($"🔍 Chargement page paiement pour abonnement {subscriptionId}");

                var userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    _logger.LogWarning("❌ Utilisateur non connecté");
                    TempData["Error"] = "Vous devez être connecté pour continuer";
                    return RedirectToPage("/Login");
                }

                // Récupérer l'abonnement
                Subscription = _subscriptionDAO.GetSubscriptionById(subscriptionId);
                if (Subscription == null)
                {
                    _logger.LogError($"❌ Abonnement {subscriptionId} introuvable");
                    TempData["Error"] = "Abonnement introuvable";
                    return RedirectToPage("/User/MyBookings");
                }

                _logger.LogInformation($"✅ Abonnement trouvé: {Subscription.CardNumber}, Prix: {Subscription.Price} MAD");

                // Vérifier que l'abonnement appartient à l'utilisateur
                if (Subscription.UserId != userId.Value)
                {
                    _logger.LogWarning($"⚠️ Utilisateur {userId} a tenté d'accéder à l'abonnement {subscriptionId} d'un autre utilisateur");
                    TempData["Error"] = "Accès non autorisé";
                    return RedirectToPage("/User/MyBookings");
                }

                // Vérifier que l'abonnement est en attente de paiement
                if (Subscription.Status != "Pending")
                {
                    _logger.LogWarning($"⚠️ Abonnement {subscriptionId} n'est pas en statut Pending (actuel: {Subscription.Status})");
                    TempData["Error"] = "Cet abonnement ne peut plus être payé";
                    return RedirectToPage("/User/MyBookings");
                }

                _logger.LogInformation($"✅ Page de paiement prête pour abonnement {subscriptionId}");
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"❌ Erreur lors du chargement de la page de paiement");
                TempData["Error"] = "Une erreur est survenue";
                return RedirectToPage("/User/MyBookings");
            }
        }

        public async Task<IActionResult> OnPostCreateCheckoutSessionAsync([FromBody] CheckoutRequest request)
        {
            try
            {
                _logger.LogInformation($"🔍 Création session Stripe pour abonnement {request.SubscriptionId}");

                // Vérifier l'authentification
                var userId = HttpContext.Session.GetInt32("UserId");
                if (!userId.HasValue)
                {
                    _logger.LogError("❌ Utilisateur non authentifié");
                    return new JsonResult(new { error = "Non authentifié" }) { StatusCode = 401 };
                }

                // Vérifier la clé Stripe
                if (string.IsNullOrEmpty(_stripeSecretKey))
                {
                    _logger.LogError("❌ Clé Stripe non configurée");
                    return new JsonResult(new { error = "Configuration Stripe manquante" }) { StatusCode = 500 };
                }

                // Récupérer l'abonnement
                var subscription = _subscriptionDAO.GetSubscriptionById(request.SubscriptionId);
                if (subscription == null)
                {
                    _logger.LogError($"❌ Abonnement {request.SubscriptionId} introuvable");
                    return new JsonResult(new { error = "Abonnement introuvable" }) { StatusCode = 404 };
                }

                // Vérifier la propriété
                if (subscription.UserId != userId.Value)
                {
                    _logger.LogError($"❌ Utilisateur {userId} n'est pas propriétaire de l'abonnement");
                    return new JsonResult(new { error = "Accès non autorisé" }) { StatusCode = 403 };
                }

                // Vérifier le statut
                if (subscription.Status != "Pending")
                {
                    _logger.LogError($"❌ Abonnement n'est pas Pending (statut: {subscription.Status})");
                    return new JsonResult(new { error = "Abonnement déjà payé ou annulé" }) { StatusCode = 400 };
                }

                // Configurer Stripe
                StripeConfiguration.ApiKey = _stripeSecretKey;
                _logger.LogInformation($"✅ Stripe configuré");

                // Préparer les URLs de callback
                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var successUrl = $"{baseUrl}/Payment/SubscriptionSuccess?session_id={{CHECKOUT_SESSION_ID}}&subscription_id={request.SubscriptionId}";
                var cancelUrl = $"{baseUrl}/Payment/SubscriptionCancel?subscription_id={request.SubscriptionId}";

                // Créer la session Stripe Checkout
                var options = new SessionCreateOptions
                {
                    PaymentMethodTypes = new List<string> { "card" },
                    LineItems = new List<SessionLineItemOptions>
                    {
                        new SessionLineItemOptions
                        {
                            PriceData = new SessionLineItemPriceDataOptions
                            {
                                UnitAmount = (long)(subscription.Price * 100), // Centimes
                                Currency = "mad",
                                ProductData = new SessionLineItemPriceDataProductDataOptions
                                {
                                    Name = $"Abonnement {subscription.SubscriptionType?.Name ?? "Wydad AC"}",
                                    Description = $"Saison {subscription.Season?.Name ?? "2024/2025"} - Carte: {subscription.CardNumber}",
                                },
                            },
                            Quantity = 1,
                        },
                    },
                    Mode = "payment",
                    SuccessUrl = successUrl,
                    CancelUrl = cancelUrl,
                    ClientReferenceId = request.SubscriptionId.ToString(),
                    Metadata = new Dictionary<string, string>
                    {
                        { "subscription_id", request.SubscriptionId.ToString() },
                        { "user_id", userId.Value.ToString() },
                        { "type", "subscription" }
                    }
                };

                // Ajouter l'email si disponible
                var userEmail = HttpContext.Session.GetString("UserEmail");
                if (!string.IsNullOrEmpty(userEmail))
                {
                    options.CustomerEmail = userEmail;
                }

                _logger.LogInformation("🚀 Création de la session Stripe...");
                var service = new SessionService();
                Session session = await service.CreateAsync(options);

                _logger.LogInformation($"✅ Session Stripe créée: {session.Id}");

                return new JsonResult(new { sessionId = session.Id });
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, $"❌ Erreur Stripe: {ex.Message}");
                return new JsonResult(new
                {
                    error = "Erreur de paiement Stripe",
                    details = ex.StripeError?.Message
                })
                { StatusCode = 500 };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"❌ Erreur: {ex.Message}");
                return new JsonResult(new
                {
                    error = "Erreur serveur",
                    details = ex.Message
                })
                { StatusCode = 500 };
            }
        }

        public class CheckoutRequest
        {
            public int SubscriptionId { get; set; }
        }
    }
}