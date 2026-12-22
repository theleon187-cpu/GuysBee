using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Reglages;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    /// <summary>Réglages connus, avec un libellé compréhensible.</summary>
    public static (string Key, string Label, string Help)[] Known =>
    [
        ("site.banner", SiteText.Pick("Bandeau d'annonce", "Announcement banner"),
            SiteText.Pick("Message affiché en haut de toutes les pages (ex. « Récolte de printemps disponible »). Laissez vide pour le masquer.",
                "Message shown at the top of every page (e.g. ‘Spring honey now available’). Leave blank to hide it.")),
        ("business.phone", SiteText.Pick("Téléphone", "Phone number"), ""),
        ("business.email", SiteText.Pick("E-mail de contact", "Contact email"), ""),
        ("business.postalCode", SiteText.Pick("Code postal", "Postcode"), ""),
        ("business.city", SiteText.Pick("Ville", "Town or city"), ""),
        ("social.instagram", SiteText.Pick("Compte Instagram", "Instagram account"),
            SiteText.Pick("Sans le @, ex. GUYs.Bee", "Omit the @, e.g. GUYs.Bee")),
        ("social.facebook", SiteText.Pick("Page Facebook", "Facebook page"),
            SiteText.Pick("Adresse complète de la page, ex. https://www.facebook.com/guysbee. Laissez vide pour masquer le lien.",
                "Full page address, e.g. https://www.facebook.com/guysbee. Leave blank to hide the link.")),
    ];

    public Dictionary<string, string> Values { get; private set; } = new();

    public async Task OnGetAsync() =>
        Values = await _db.SiteSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);

    public async Task<IActionResult> OnPostAsync(Dictionary<string, string> values)
    {
        if (values.TryGetValue("social.facebook", out var fb) && !string.IsNullOrWhiteSpace(fb)
            && !fb.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = SiteText.Pick("Le lien Facebook doit commencer par https://.", "The Facebook link must start with https://.");
            return RedirectToPage();
        }
        var existing = await _db.SiteSettings.ToDictionaryAsync(s => s.Key);
        foreach (var (key, _, _) in Known)
        {
            var value = values.TryGetValue(key, out var v) ? v?.Trim() ?? "" : "";
            if (existing.TryGetValue(key, out var setting)) setting.Value = value;
            else _db.SiteSettings.Add(new SiteSetting { Key = key, Value = value });
        }
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Réglages enregistrés.", "Settings saved.");
        return RedirectToPage();
    }
}
