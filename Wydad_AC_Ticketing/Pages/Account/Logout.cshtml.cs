using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Wydad_AC_Ticketing.Pages.Account
{
    public class LogoutModel : PageModel
    {
        public IActionResult OnGet()
        {
            // Supprimer la session complète
            HttpContext.Session.Clear();

            // Supprimer le cookie d’authentification si tu utilises un cookie custom
            if (Request.Cookies.ContainsKey("UserSession"))
            {
                Response.Cookies.Delete("UserSession");
            }

            // Redirection vers login
            return RedirectToPage("/Accueil");
        }
    }
}
