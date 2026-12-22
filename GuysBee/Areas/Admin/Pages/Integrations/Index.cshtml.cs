using GuysBee.Services;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GuysBee.Areas.Admin.Pages.Integrations;

public class IndexModel : PageModel
{
    private readonly IntegrationSettings _settings;
    private readonly IntegrationConnector _connector;

    public IndexModel(IntegrationSettings settings, IntegrationConnector connector)
    {
        _settings = settings;
        _connector = connector;
    }

    [BindProperty] public PayPalSettings PayPal { get; set; } = new();
    [BindProperty] public InvoiceSettings Invoice { get; set; } = new();
    [BindProperty] public ColissimoSettings Colissimo { get; set; } = new();
    [BindProperty] public string? PayPalSecret { get; set; }
    [BindProperty] public string? ColissimoPassword { get; set; }

    public bool PayPalHasSecret { get; private set; }
    public bool ColissimoHasPassword { get; private set; }

    public async Task OnGetAsync() => await LoadAsync();

    private async Task LoadAsync()
    {
        PayPal = await _settings.GetPayPalAsync();
        Invoice = await _settings.GetInvoiceAsync();
        Colissimo = await _settings.GetColissimoAsync();
        PayPalHasSecret = !string.IsNullOrEmpty(PayPal.Secret);
        ColissimoHasPassword = !string.IsNullOrEmpty(Colissimo.Password);
        PayPal.Secret = "";
        Colissimo.Password = "";
    }

    public async Task<IActionResult> OnPostPayPalAsync()
    {
        await _settings.SavePayPalAsync(PayPal, PayPalSecret);
        TempData["Message"] = SiteText.Pick("Réglages PayPal enregistrés.", "PayPal settings saved.");
        return RedirectToPage(null, null, "paypal");
    }

    public async Task<IActionResult> OnPostTestPayPalAsync()
    {
        await _settings.SavePayPalAsync(PayPal, PayPalSecret);
        var result = await _connector.TestPayPalAsync(await _settings.GetPayPalAsync());
        TempData[result.Ok ? "Message" : "Error"] = ConnectionLabel(result);
        return RedirectToPage(null, null, "paypal");
    }

    public async Task<IActionResult> OnPostClearPayPalSecretAsync()
    {
        await _settings.ClearPayPalSecretAsync();
        TempData["Message"] = SiteText.Pick("Clé secrète PayPal supprimée.", "PayPal secret key deleted.");
        return RedirectToPage(null, null, "paypal");
    }

    public async Task<IActionResult> OnPostInvoiceAsync()
    {
        await _settings.SaveInvoiceAsync(Invoice);
        TempData["Message"] = SiteText.Pick("Informations de facturation enregistrées.", "Invoice details saved.");
        return RedirectToPage(null, null, "facturation");
    }

    public async Task<IActionResult> OnPostColissimoAsync()
    {
        await _settings.SaveColissimoAsync(Colissimo, ColissimoPassword);
        TempData["Message"] = SiteText.Pick("Réglages Colissimo et points relais enregistrés.", "Colissimo and collection point settings saved.");
        return RedirectToPage(null, null, "colissimo");
    }

    public async Task<IActionResult> OnPostTestColissimoAsync()
    {
        await _settings.SaveColissimoAsync(Colissimo, ColissimoPassword);
        var result = await _connector.TestColissimoAsync(await _settings.GetColissimoAsync());
        TempData[result.Ok ? "Message" : "Error"] = ConnectionLabel(result);
        return RedirectToPage(null, null, "colissimo");
    }

    public async Task<IActionResult> OnPostClearColissimoPasswordAsync()
    {
        await _settings.ClearColissimoPasswordAsync();
        TempData["Message"] = SiteText.Pick("Mot de passe Colissimo supprimé.", "Colissimo password deleted.");
        return RedirectToPage(null, null, "colissimo");
    }

    // The shared connector returns display text rather than a result code.
    private static string ConnectionLabel(ConnectionResult result) => SiteText.Pick(result.Message, result.Message switch
    {
        "Renseignez l'identifiant client et la clé secrète PayPal." => "Enter the PayPal client ID and secret key.",
        "Connexion PayPal réussie en mode réel." => "Connected to PayPal in live mode.",
        "Connexion PayPal réussie en mode test (sandbox)." => "Connected to PayPal in test mode (sandbox).",
        "PayPal a refusé les identifiants en mode réel. Vérifiez qu'ils correspondent bien à ce mode." => "PayPal rejected the credentials in live mode. Check that you are using live credentials.",
        "PayPal a refusé les identifiants en mode test (sandbox). Vérifiez qu'ils correspondent bien à ce mode." => "PayPal rejected the credentials in test mode. Check that you are using sandbox credentials.",
        "Impossible de joindre PayPal pour le moment. Réessayez dans un instant." => "PayPal could not be reached. Try again shortly.",
        "Renseignez le numéro de contrat et le mot de passe Colissimo." => "Enter the Colissimo contract number and password.",
        "Colissimo a refusé les identifiants. Vérifiez le numéro de contrat et le mot de passe." => "Colissimo rejected the credentials. Check the contract number and password.",
        "Colissimo n'a pas fourni d'accès au choix de point relais pour ce contrat." => "Colissimo did not provide access to collection point selection for this contract.",
        "Connexion Colissimo réussie." => "Connected to Colissimo.",
        "Impossible de joindre Colissimo pour le moment. Réessayez dans un instant." => "Colissimo could not be reached. Try again shortly.",
        _ => result.Ok ? "Connection test passed." : "Connection test failed."
    });
}
