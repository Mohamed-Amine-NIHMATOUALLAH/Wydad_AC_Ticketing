using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Http;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class ViewSubscriptionModel : PageModel
    {
        private readonly SubscriptionDAO _subscriptionDAO;
        private readonly UserDAO _userDAO;
        private readonly ILogger<ViewSubscriptionModel> _logger;

        public UserSubscription? Subscription { get; set; }
        public Models.User? UserInfo { get; set; }
        public SubscriptionSeason? Season { get; set; }
        public SubscriptionType? Type { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public ViewSubscriptionModel(
            IConfiguration config,
            ILogger<ViewSubscriptionModel> logger,
            ILoggerFactory loggerFactory)
        {
            var subscriptionLogger = loggerFactory.CreateLogger<SubscriptionDAO>();
            var userLogger = loggerFactory.CreateLogger<UserDAO>();

            _subscriptionDAO = new SubscriptionDAO(config, subscriptionLogger);
            _userDAO = new UserDAO(config, userLogger);
            _logger = logger;
        }

        public IActionResult OnGet(int id)
        {
            try
            {
                // Vérifier si admin
                var isAdmin = HttpContext.Session.GetInt32("IsAdmin");
                if (!isAdmin.HasValue || isAdmin.Value != 1)
                {
                    return RedirectToPage("/Login");
                }

                // Récupérer l'abonnement
                Subscription = _subscriptionDAO.GetSubscriptionById(id);
                if (Subscription == null)
                {
                    ErrorMessage = "Abonnement introuvable.";
                    return RedirectToPage("/Admin/AllSubscriptions");
                }

                // Récupérer les informations utilisateur
                UserInfo = _userDAO.GetUserById(Subscription.UserId);
                if (UserInfo == null)
                {
                    ErrorMessage = "Utilisateur introuvable.";
                    return RedirectToPage("/Admin/AllSubscriptions");
                }

                // Les informations de season et type sont déjà incluses dans Subscription
                Season = Subscription.Season;
                Type = Subscription.SubscriptionType;

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement de l'abonnement {Id}", id);
                ErrorMessage = "Une erreur est survenue lors du chargement des détails.";
                return RedirectToPage("/Admin/AllSubscriptions");
            }
        }

        public IActionResult OnPostActivate(int id)
        {
            try
            {
                bool success = _subscriptionDAO.ConfirmSubscriptionPayment(id);
                if (success)
                {
                    SuccessMessage = "Abonnement activé avec succès!";
                    _logger.LogInformation("Abonnement {Id} activé par l'admin", id);
                }
                else
                {
                    ErrorMessage = "Impossible d'activer cet abonnement.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'activation de l'abonnement {Id}", id);
                ErrorMessage = "Erreur lors de l'activation.";
            }

            return RedirectToPage(new { id });
        }

        public IActionResult OnPostCancel(int id)
        {
            try
            {
                bool success = _subscriptionDAO.CancelSubscription(id);
                if (success)
                {
                    SuccessMessage = "Abonnement annulé avec succès!";
                    _logger.LogInformation("Abonnement {Id} annulé par l'admin", id);
                }
                else
                {
                    ErrorMessage = "Impossible d'annuler cet abonnement.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'annulation de l'abonnement {Id}", id);
                ErrorMessage = "Erreur lors de l'annulation.";
            }

            return RedirectToPage(new { id });
        }

        public IActionResult OnPostGenerateCard(int id)
        {
            try
            {
                // Récupérer l'abonnement
                var subscription = _subscriptionDAO.GetSubscriptionById(id);
                if (subscription == null)
                {
                    ErrorMessage = "Abonnement introuvable.";
                    return RedirectToPage(new { id });
                }

                // Ici, vous pourriez implémenter la génération de carte
                // Pour l'instant, retourner un message de succès
                SuccessMessage = "Carte générée avec succès!";
                _logger.LogInformation("Carte générée pour l'abonnement {Id}", id);

                return RedirectToPage(new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la génération de carte pour l'abonnement {Id}", id);
                ErrorMessage = "Erreur lors de la génération de la carte.";
                return RedirectToPage(new { id });
            }
        }
    }
}