using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Accueil;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IHtmlCleaner _cleaner;
    public IndexModel(AppDbContext db, IHtmlCleaner cleaner) { _db = db; _cleaner = cleaner; }

    public List<HomeSection> Sections { get; private set; } = new();

    public static string KindLabel(string kind) => kind switch
    {
        "Hero" => SiteText.Pick("Bandeau d'accueil", "Home page banner"),
        "ProduitsDeSaison" => SiteText.Pick("Nos produits", "Our products"),
        "Calendrier" => SiteText.Pick("Le mois à la ruche", "This month at the hive"),
        "Actualites" => SiteText.Pick("Actualités", "News"),
        "PointsDeVente" => SiteText.Pick("Points de vente", "Stockists"),
        _ => SiteText.Pick("Texte libre", "Text block")
    };

    public List<Category> Categories { get; private set; } = new();

    public static string? SlugOf(string? url)
    {
        const string key = "gamme=";
        var i = url?.IndexOf(key, StringComparison.Ordinal) ?? -1;
        return i < 0 ? null : url![(i + key.Length)..];
    }

    public async Task OnGetAsync()
    {
        Sections = await _db.HomeSections.AsNoTracking().Where(s => s.Kind != "Etapes").OrderBy(s => s.SortOrder).ToListAsync();
        Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
    }

    public async Task<IActionResult> OnPostAddRangeAsync()
    {
        var max = await _db.HomeSections.Select(s => (int?)s.SortOrder).MaxAsync() ?? 0;
        _db.HomeSections.Add(new HomeSection { Kind = "ProduitsDeSaison", Title = "Nos produits", ButtonLabel = "Voir tous les produits", ButtonUrl = "/Produits", SortOrder = max + 1 });
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Bloc de produits ajouté en bas de l'accueil.", "Product block added to the bottom of the home page.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id, string? title, string? subtitle, string? bodyHtml,
        string? buttonLabel, string? buttonUrl, string? categorySlug, bool isVisible, int sortOrder,
        string? titleEn, string? subtitleEn, string? bodyHtmlEn, string? buttonLabelEn)
    {
        var s = await _db.HomeSections.FindAsync(id);
        if (s is null || s.Kind == "Etapes") return NotFound();
        if (s.Kind != "ProduitsDeSaison" && !string.IsNullOrWhiteSpace(buttonUrl) && !TextTools.IsSafeUrl(buttonUrl))
        {
            TempData["Error"] = SiteText.Pick("Le lien du bouton doit commencer par / ou https://.", "The button link must start with / or https://.");
            return RedirectToPage();
        }
        if (s.Kind == "ProduitsDeSaison" && !string.IsNullOrEmpty(categorySlug) && !await _db.Categories.AnyAsync(c => c.Slug == categorySlug))
        {
            TempData["Error"] = SiteText.Pick("Cette gamme n'existe plus.", "This range no longer exists.");
            return RedirectToPage();
        }
        s.Title = title?.Trim();
        if (Request.Form.ContainsKey(nameof(titleEn))) s.TitleEn = titleEn?.Trim();
        s.Subtitle = subtitle?.Trim();
        if (Request.Form.ContainsKey(nameof(subtitleEn))) s.SubtitleEn = subtitleEn?.Trim();
        if (s.Kind == "Texte")
        {
            s.BodyHtml = _cleaner.Clean(bodyHtml);
            if (Request.Form.ContainsKey(nameof(bodyHtmlEn))) s.BodyHtmlEn = string.IsNullOrWhiteSpace(bodyHtmlEn) ? null : _cleaner.Clean(bodyHtmlEn);
        }
        s.ButtonLabel = buttonLabel?.Trim();
        if (s.Kind is ("Hero" or "ProduitsDeSaison") && Request.Form.ContainsKey(nameof(buttonLabelEn))) s.ButtonLabelEn = buttonLabelEn?.Trim();
        s.ButtonUrl = s.Kind == "ProduitsDeSaison"
            ? (string.IsNullOrEmpty(categorySlug) ? "/Produits" : "/Produits?gamme=" + categorySlug)
            : buttonUrl?.Trim();
        s.IsVisible = isVisible;
        s.SortOrder = sortOrder;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"Bloc « {KindLabel(s.Kind)} » enregistré.", $"“{KindLabel(s.Kind)}” block saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMoveAsync(int id, int direction)
    {
        var list = await _db.HomeSections.Where(s => s.Kind != "Etapes").OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToListAsync();
        var i = list.FindIndex(s => s.Id == id);
        var j = i + direction;
        if (i >= 0 && j >= 0 && j < list.Count)
            (list[i], list[j]) = (list[j], list[i]);
        for (var k = 0; k < list.Count; k++) list[k].SortOrder = k + 1;
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddTextAsync()
    {
        var max = await _db.HomeSections.Select(s => (int?)s.SortOrder).MaxAsync() ?? 0;
        _db.HomeSections.Add(new HomeSection { Kind = "Texte", Title = "Nouveau texte", BodyHtml = "<p></p>", SortOrder = max + 1 });
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Bloc de texte ajouté en bas de l'accueil.", "Text block added to the bottom of the home page.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var s = await _db.HomeSections.FindAsync(id);
        if (s is { Kind: "Texte" } || (s is { Kind: "ProduitsDeSaison" } && await _db.HomeSections.CountAsync(x => x.Kind == "ProduitsDeSaison") > 1))
        {
            _db.HomeSections.Remove(s);
            await _db.SaveChangesAsync();
            TempData["Message"] = SiteText.Pick("Bloc supprimé.", "Block deleted.");
        }
        return RedirectToPage();
    }
}
