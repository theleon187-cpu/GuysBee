using System.ComponentModel.DataAnnotations;
using GuysBee.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GuysBee.Areas.Admin.Pages;

public class LoginModel : PageModel
{
    private readonly SignInManager<IdentityUser> _signIn;
    public LoginModel(SignInManager<IdentityUser> signIn) => _signIn = signIn;

    [BindProperty] public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.EmailRequired))]
        [EmailAddress(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.EmailInvalid))]
        public string Email { get; set; } = "";

        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.PasswordRequired))]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }

    public static class ValidationText
    {
        public static string EmailRequired => SiteText.Pick("Merci d'indiquer votre e-mail.", "Enter your email address.");
        public static string EmailInvalid => SiteText.Pick("Indiquez une adresse e-mail valide.", "Enter a valid email address.");
        public static string PasswordRequired => SiteText.Pick("Merci d'indiquer votre mot de passe.", "Enter your password.");
    }

    public IActionResult OnGet(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true && User.IsInRole(GuysBee.Services.DbInitializer.AdminRole))
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToPage("/Index");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        if (!ModelState.IsValid) return Page();

        var result = await _signIn.PasswordSignInAsync(Input.Email, Input.Password, isPersistent: false, lockoutOnFailure: true);
        if (result.Succeeded)
            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToPage("/Index");

        ModelState.AddModelError("", result.IsLockedOut
            ? SiteText.Pick("Compte temporairement bloqué. Réessayez dans quelques minutes.", "Your account is temporarily locked. Try again in a few minutes.")
            : SiteText.Pick("E-mail ou mot de passe incorrect.", "Incorrect email address or password."));
        return Page();
    }
}
