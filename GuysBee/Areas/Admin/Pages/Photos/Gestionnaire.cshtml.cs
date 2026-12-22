using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Photos;

public class GestionnaireModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly MediaService _media;

    public GestionnaireModel(AppDbContext db, MediaService media)
    {
        _db = db;
        _media = media;
    }

    public List<MediaAsset> Items { get; private set; } = new();

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Theme { get; set; }

    public string[] Themes => IndexModel.Themes;

    public async Task OnGetAsync()
    {
        var query = _db.MediaAssets.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(Theme)) query = query.Where(m => m.Theme == Theme);
        var list = await query.OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToListAsync();
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim();
            list = list.Where(m =>
                (m.Caption?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                || (m.CaptionEn?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                || (m.AltText?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                || (m.AltTextEn?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                || m.SourceFileName.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        Items = list;
    }

    private IActionResult Back() => RedirectToPage(new { Q, Theme });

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
        TempData["Message"] = SiteText.Pick($"{added} photo(s) ajoutée(s) (en brouillon).", $"{added} {(added == 1 ? "photo" : "photos")} added as {(added == 1 ? "a draft" : "drafts")}.");
        return Back();
    }

    public async Task<IActionResult> OnPostStatusAsync(int id, MediaStatus status)
    {
        var m = await _db.MediaAssets.FindAsync(id);
        if (m is null) return NotFound();
        m.Status = status;
        if (status != MediaStatus.Published) m.ShowInHero = false;
        await _db.SaveChangesAsync();
        TempData["Message"] = status switch
        {
            MediaStatus.Published => SiteText.Pick("Photo publiée sur le site.", "Photo published on the site."),
            MediaStatus.Hidden => SiteText.Pick("Photo masquée.", "Photo hidden."),
            _ => SiteText.Pick("Photo remise en brouillon.", "Photo moved back to drafts.")
        };
        return Back();
    }

    public async Task<IActionResult> OnPostHeroAsync(int id)
    {
        var m = await _db.MediaAssets.FindAsync(id);
        if (m is null) return NotFound();
        if (m.ShowInHero)
        {
            m.ShowInHero = false;
            TempData["Message"] = SiteText.Pick("Photo retirée du carrousel.", "Photo removed from the carousel.");
        }
        else
        {
            m.ShowInHero = true;
            m.Status = MediaStatus.Published;
            TempData["Message"] = SiteText.Pick("Photo ajoutée au carrousel de l'accueil.", "Photo added to the homepage carousel.");
        }
        await _db.SaveChangesAsync();
        return Back();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id, string? caption, string? alt, string? photoTheme, string? photoSeason, string? captionEn = null, string? altEn = null)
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
        m.Theme = photoTheme;
        m.Season = photoSeason;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Photo enregistrée.", "Photo saved.");
        return Back();
    }

    public async Task<IActionResult> OnPostMoveAsync(int id, int direction)
    {
        var all = await _db.MediaAssets.OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToListAsync();
        for (var i = 0; i < all.Count; i++) all[i].SortOrder = i;
        var idx = all.FindIndex(m => m.Id == id);
        var target = idx + (direction < 0 ? -1 : 1);
        if (idx >= 0 && target >= 0 && target < all.Count)
            (all[idx].SortOrder, all[target].SortOrder) = (all[target].SortOrder, all[idx].SortOrder);
        await _db.SaveChangesAsync();
        return Back();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        await _media.DeleteAsync(id);
        TempData["Message"] = SiteText.Pick("Photo supprimée.", "Photo deleted.");
        return Back();
    }
}
