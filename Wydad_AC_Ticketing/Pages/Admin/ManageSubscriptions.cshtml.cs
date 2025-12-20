// Pages/Admin/ManageSubscriptions.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wydad_AC_Ticketing.DATA;
using Wydad_AC_Ticketing.Models;

namespace Wydad_AC_Ticketing.Pages.Admin
{
    public class ManageSubscriptionsModel : PageModel
    {
        private readonly SubscriptionDAO _subscriptionDAO;
        private readonly ILogger<ManageSubscriptionsModel> _logger;

        public ManageSubscriptionsModel(SubscriptionDAO subscriptionDAO, ILogger<ManageSubscriptionsModel> logger)
        {
            _subscriptionDAO = subscriptionDAO;
            _logger = logger;
        }

        public List<SubscriptionType> SubscriptionTypes { get; set; }
        public SubscriptionSeason ActiveSeason { get; set; }

        [BindProperty]
        public int TypeId { get; set; }

        [BindProperty]
        public decimal NewPrice { get; set; }

        [TempData]
        public string SuccessMessage { get; set; }

        [TempData]
        public string ErrorMessage { get; set; }

        public void OnGet()
        {
            LoadData();
        }

        public IActionResult OnPostUpdatePrice()
        {
            if (NewPrice <= 0)
            {
                ErrorMessage = "Le prix doit être supérieur à 0.";
                LoadData();
                return Page();
            }

            bool success = _subscriptionDAO.UpdateTypePrice(TypeId, NewPrice);

            if (success)
            {
                SuccessMessage = "Prix mis à jour avec succès.";
                _logger.LogInformation($"Prix mis à jour pour le type {TypeId}: {NewPrice} MAD");
            }
            else
            {
                ErrorMessage = "Erreur lors de la mise à jour du prix.";
            }

            return RedirectToPage();
        }

        private void LoadData()
        {
            SubscriptionTypes = _subscriptionDAO.GetAllActiveTypes();
            ActiveSeason = _subscriptionDAO.GetActiveSeason();
        }
    }
}
