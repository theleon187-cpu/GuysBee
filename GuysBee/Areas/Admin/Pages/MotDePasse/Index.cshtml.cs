using System.ComponentModel.DataAnnotations;
using GuysBee.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GuysBee.Areas.Admin.Pages.MotDePasse;

public class IndexModel : PageModel
{
    private readonly UserManager<IdentityUser> _users;
    private readonly SignInManager<IdentityUser> _signIn;

    public IndexModel(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn)
    {
        _users = users;
        _signIn = signIn;
    }

    [BindProperty] public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.CurrentRequired))]
        [DataType(DataType.Password)]
        public string Current { get; set; } = "";

        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.NewRequired))]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 10, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.NewLength))]
        public string New { get; set; } = "";

        [DataType(DataType.Password)]
        [Compare(nameof(New), ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.ConfirmMismatch))]
        public string Confirm { get; set; } = "";
    }

    public static class ValidationText
    {
        public static string CurrentRequired => SiteText.Pick("Merci d'indiquer votre mot de passe actuel.", "Enter your current password.");
        public static string NewRequired => SiteText.Pick("Merci de choisir un nouveau mot de passe.", "Choose a new password.");
        public static string NewLength => SiteText.Pick("Le nouveau mot de passe doit contenir entre 10 et 100 caractères.", "Your new password must be between 10 and 100 characters long.");
        public static string ConfirmMismatch => SiteText.Pick("Les deux mots de passe ne sont pas identiques.", "The passwords do not match.");
    }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _users.ChangePasswordAsync(user, Input.Current, Input.New);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", Translate(error));
            return Page();
        }
        await _signIn.RefreshSignInAsync(user);
        TempData["Message"] = SiteText.Pick("Mot de passe modifié. Pensez à le noter en lieu sûr.", "Password changed. Keep it somewhere secure.");
        return RedirectToPage();
    }

    private static string Translate(IdentityError e) => e.Code switch
    {
        "PasswordMismatch" => SiteText.Pick("Le mot de passe actuel est incorrect.", "Your current password is incorrect."),
        "PasswordTooShort" => SiteText.Pick("Le nouveau mot de passe est trop court.", "Your new password is too short."),
        "PasswordRequiresDigit" => SiteText.Pick("Le nouveau mot de passe doit contenir au moins un chiffre.", "Your new password must contain at least one number."),
        "PasswordRequiresLower" => SiteText.Pick("Le nouveau mot de passe doit contenir au moins une minuscule.", "Your new password must contain at least one lower-case letter."),
        "PasswordRequiresUpper" => SiteText.Pick("Le nouveau mot de passe doit contenir au moins une majuscule.", "Your new password must contain at least one upper-case letter."),
        "PasswordRequiresNonAlphanumeric" => SiteText.Pick("Le nouveau mot de passe doit contenir au moins un caractère spécial (! ? # ...).", "Your new password must contain at least one special character (! ? # ...)."),
        "PasswordRequiresUniqueChars" => SiteText.Pick("Le nouveau mot de passe doit contenir des caractères plus variés.", "Use a wider variety of characters in your new password."),
        _ => SiteText.Pick("Impossible de modifier le mot de passe. Réessayez.", "Could not change your password. Try again.")
    };
}
