using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Photos;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly MediaService _media;

    public IndexModel(AppDbContext db, MediaService media)
    {
        _db = db;
        _media = media;
    }

    public List<MediaAsset> Items { get; private set; } = new();
    public string SourceFolder => _media.SourceFolder;

    public static readonly string[] Themes =
        ["", "Ruches", "Abeilles", "Récolte", "Pots de miel", "Paysage et fleurs", "Matériel", "Apiculteur", "Marché et événements", "Autre"];
    public static readonly string[] Seasons = ["", "Printemps", "Été", "Automne", "Hiver"];

    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true)] public string? Filter { get; set; }
    public int CountAll { get; private set; }    public int CountDraft { get; private set; }
    public int CountPublished { get; private set; }
    public int CountHidden { get; private set; }
    public int CountNoAlt { get; private set; }

    public async Task OnGetAsync()
    {
        var all = await _db.MediaAssets.AsNoTracking().OrderBy(m => m.SortOrder).ToListAsync();
        CountAll = all.Count;
        CountDraft = all.Count(m => m.Status == MediaStatus.Draft);
        CountPublished = all.Count(m => m.Status == MediaStatus.Published);
        CountHidden = all.Count(m => m.Status == MediaStatus.Hidden);
        CountNoAlt = all.Count(m => string.IsNullOrWhiteSpace(m.AltText));
        Items = Filter switch
        {
            "brouillon" => all.Where(m => m.Status == MediaStatus.Draft).ToList(),
            "publiee" => all.Where(m => m.Status == MediaStatus.Published).ToList(),
            "masquee" => all.Where(m => m.Status == MediaStatus.Hidden).ToList(),
            "sansdescription" => all.Where(m => string.IsNullOrWhiteSpace(m.AltText)).ToList(),
            _ => all
        };
    }

    public async Task<IActionResult> OnPostBulkAsync(List<int> ids, string? action, string? theme, string? season, string? filter)
    {
        if (ids is null || ids.Count == 0)
        {
            TempData["Error"] = SiteText.Pick("Cochez d'abord une ou plusieurs photos.", "Select one or more photos first.");
            return RedirectToPage(new { Filter = filter });
        }
        if (action == "supprimer")
        {
            foreach (var id in ids) await _media.DeleteAsync(id);
            TempData["Message"] = SiteText.Pick($"{ids.Count} photo(s) supprimée(s).", $"{ids.Count} {(ids.Count == 1 ? "photo" : "photos")} deleted.");
            return RedirectToPage(new { Filter = filter });
        }
        var items = await _db.MediaAssets.Where(m => ids.Contains(m.Id)).ToListAsync();
        foreach (var m in items)
        {
            switch (action)
            {
                case "publier": m.Status = MediaStatus.Published; break;
                case "masquer": m.Status = MediaStatus.Hidden; m.ShowInHero = false; break;
                case "brouillon": m.Status = MediaStatus.Draft; m.ShowInHero = false; break;
                case "classer":
                    if (!string.IsNullOrEmpty(theme)) m.Theme = theme;
                    if (!string.IsNullOrEmpty(season)) m.Season = season;
                    break;
            }
        }
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"{items.Count} photo(s) mise(s) à jour.", $"{items.Count} {(items.Count == 1 ? "photo" : "photos")} updated.");
        return RedirectToPage(new { Filter = filter });
    }

    public async Task<IActionResult> OnPostImportAsync(int? maxWidth)
    {
        var r = await _media.ImportFolderAsync(maxWidth);
        TempData["Message"] = SiteText.Pick(
            $"Import terminé : {r.Imported} photo(s) ajoutée(s), {r.Duplicates} doublon(s) ignoré(s), {r.Errors} erreur(s).",
            $"Import complete: {r.Imported} {(r.Imported == 1 ? "photo" : "photos")} added, {r.Duplicates} {(r.Duplicates == 1 ? "duplicate" : "duplicates")} skipped, {r.Errors} {(r.Errors == 1 ? "error" : "errors")}.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUploadAsync(List<IFormFile> files, int? maxWidth)
    {
        var added = 0;
        var errors = new List<string>();
        foreach (var f in files.Where(f => f.Length > 0))
        {
            try { if (await _media.AddUploadAsync(f, maxWidth) is not null) added++; }
            catch (InvalidOperationException ex) { errors.Add($"{f.FileName}: {PhotoUi.UploadError(ex.Message)}"); }
            catch (Exception ex) when (ex is SixLabors.ImageSharp.ImageFormatException or SixLabors.ImageSharp.UnknownImageFormatException)
            {
                errors.Add($"{f.FileName}: {PhotoUi.UnreadableImage}");
            }
        }
        if (errors.Count > 0) TempData["Error"] = string.Join(" ", errors);
        TempData["Message"] = SiteText.Pick($"{added} photo(s) ajoutée(s).", $"{added} {(added == 1 ? "photo" : "photos")} added.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleHeroAsync(int id)
    {
        var m = await _db.MediaAssets.FindAsync(id);
        if (m is null) return NotFound();
        if (!m.ShowInHero)
        {
            m.ShowInHero = true;
            m.Status = MediaStatus.Published;
            TempData["Message"] = SiteText.Pick("Photo ajoutée au carrousel de l'accueil.", "Photo added to the homepage carousel.");
        }
        else
        {
            m.ShowInHero = false;
            TempData["Message"] = SiteText.Pick("Photo retirée du carrousel.", "Photo removed from the carousel.");
        }
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id, string? caption, string? alt, string? theme, string? season, MediaStatus status, bool showInHero, string? captionEn = null, string? altEn = null)
    {
        var m = await _db.MediaAssets.FindAsync(id);
        if (m is null) return NotFound();
        m.Caption = caption?.Trim();
        m.AltText = alt?.Trim();
        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync();
            if (form.ContainsKey(nameof(captionEn))) m.CaptionEn = captionEn?.Trim();
            if (form.ContainsKey(nameof(altEn))) m.AltTextEn = altEn?.Trim();
        }
        m.Theme = theme;
        m.Season = season;
        m.Status = status;
        m.ShowInHero = showInHero;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Photo enregistrée.", "Photo saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        await _media.DeleteAsync(id);
        TempData["Message"] = SiteText.Pick("Photo supprimée.", "Photo deleted.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostPublishAllAsync()
    {
        var drafts = await _db.MediaAssets.Where(m => m.Status == MediaStatus.Draft).ToListAsync();
        foreach (var m in drafts) m.Status = MediaStatus.Published;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"{drafts.Count} photo(s) publiée(s).", $"{drafts.Count} {(drafts.Count == 1 ? "photo" : "photos")} published.");
        return RedirectToPage();
    }
}
