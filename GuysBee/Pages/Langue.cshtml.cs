using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace GuysBee.Pages;

public class LangueModel : PageModel
{
    public IActionResult OnPost(string culture, string? returnUrl)
    {
        culture = culture == "en" ? "en-GB" : "fr-FR";
        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, HttpOnly = true, SameSite = SameSiteMode.Lax });

        if (string.IsNullOrWhiteSpace(returnUrl) || !Url.IsLocalUrl(returnUrl))
            return LocalRedirect("/");

        var target = Url.Content(returnUrl).Split('#', 2);
        var path = target[0].Split('?', 2);
        var query = QueryHelpers.ParseQuery(path.Length == 2 ? path[1] : "");
        query.Remove("culture");
        query.Remove("ui-culture");
        return LocalRedirect(path[0] + QueryString.Create(query) + (target.Length == 2 ? "#" + target[1] : ""));
    }
}
