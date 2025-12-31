using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace URC.Controllers
{
    public class LanguageController : Controller
    {
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SetLanguage(string culture, string returnUrl)
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) }  // ذخیره زبان تا ۱ سال
            );

            return LocalRedirect(returnUrl);
        }
    }
}
