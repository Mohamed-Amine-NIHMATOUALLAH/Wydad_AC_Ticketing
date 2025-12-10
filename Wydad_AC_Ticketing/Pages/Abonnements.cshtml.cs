// Abonnements.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages
{
    public class AbonnementsModel : PageModel
    {
        private readonly SubscriptionDAO _subscriptionDAO;
        private readonly ILogger<AbonnementsModel> _logger;

        public AbonnementsModel(SubscriptionDAO subscriptionDAO, ILogger<AbonnementsModel> logger)
        {
            _subscriptionDAO = subscriptionDAO;
            _logger = logger;
        }

        public List<SubscriptionOfferDTO> Offers { get; set; }
        public SubscriptionSeason ActiveSeason { get; set; }
        public List<UserSubscription> UserSubscriptions { get; set; }
        public bool IsLoggedIn { get; set; }
        public int? UserId { get; set; }

        [TempData]
        public string SuccessMessage { get; set; }

        [TempData]
        public string ErrorMessage { get; set; }

        public void OnGet()
        {
            // Vérifier si l'utilisateur est connecté
            UserId = HttpContext.Session.GetInt32("UserId");
            IsLoggedIn = UserId.HasValue;

            // Charger les offres disponibles
            Offers = _subscriptionDAO.GetActiveOffers();
            ActiveSeason = _subscriptionDAO.GetActiveSeason();

            // Si connecté, charger ses abonnements
            if (IsLoggedIn)
            {
                UserSubscriptions = _subscriptionDAO.GetUserSubscriptions(UserId.Value);
            }
        }

        public IActionResult OnPostOrder(int typeId, decimal price)
        {
            // Vérifier si l'utilisateur est connecté
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue)
            {
                ErrorMessage = "Vous devez être connecté pour commander un abonnement";
                return RedirectToPage("/Login");
            }

            var activeSeason = _subscriptionDAO.GetActiveSeason();
            if (activeSeason == null)
            {
                ErrorMessage = "Aucune saison active disponible";
                return RedirectToPage();
            }

            // Vérifier si l'utilisateur a déjà un abonnement pour cette saison
            if (_subscriptionDAO.HasValidSubscription(userId.Value, activeSeason.Id))
            {
                ErrorMessage = "Vous avez déjà un abonnement actif pour cette saison";
                return RedirectToPage();
            }

            var order = new SubscriptionOrderDTO
            {
                UserId = userId.Value,
                SubscriptionTypeId = typeId,
                SeasonId = activeSeason.Id,
                Price = price
            };

            int subscriptionId = _subscriptionDAO.CreateUserSubscription(order);

            if (subscriptionId > 0)
            {
                SuccessMessage = "Votre abonnement a été créé avec succès ! Vous recevrez un email avec les détails.";
                _logger.LogInformation($"Abonnement créé: ID={subscriptionId} pour utilisateur {userId.Value}");
                return RedirectToPage("/User/MyBookings");
            }
            else if (subscriptionId == -1)
            {
                ErrorMessage = "Vous avez déjà un abonnement actif pour cette saison";
            }
            else
            {
                ErrorMessage = "Une erreur est survenue lors de la création de votre abonnement";
            }

            return RedirectToPage();
        }
    }
}
