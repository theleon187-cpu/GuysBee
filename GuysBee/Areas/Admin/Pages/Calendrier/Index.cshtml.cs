using System.Globalization;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Calendrier;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly GuysBee.Services.MediaService _media;
    private readonly GuysBee.Services.IHtmlCleaner _cleaner;
    public IndexModel(AppDbContext db, GuysBee.Services.MediaService media, GuysBee.Services.IHtmlCleaner cleaner) { _db = db; _media = media; _cleaner = cleaner; }

    public List<HiveCalendarEntry> Entries { get; private set; } = new();

    public static string MonthName(int month)
    {
        var culture = CultureInfo.GetCultureInfo(SiteText.Pick("fr-FR", "en-GB"));
        return culture.TextInfo.ToTitleCase(culture.DateTimeFormat.GetMonthName(Math.Clamp(month, 1, 12)));
    }

    public async Task OnGetAsync() =>
        Entries = await _db.HiveCalendarEntries.AsNoTracking().Include(e => e.Media).OrderBy(e => e.Month).ToListAsync();

    public async Task<IActionResult> OnPostSaveAsync(int id, string title, string? whatBeesDo, string? whatBeekeeperDoes,
        string? titleEn, string? whatBeesDoEn, string? whatBeekeeperDoesEn, bool isVisible, IFormFile? photo, bool removePhoto)
    {
        var e = await _db.HiveCalendarEntries.FindAsync(id);
        if (e is null) return NotFound();
        if (string.IsNullOrWhiteSpace(title))
        {
            TempData["Error"] = SiteText.Pick("Le titre est obligatoire.", "Enter a title.");
            return RedirectToPage();
        }
        e.Title = title.Trim();
        e.WhatBeesDo = _cleaner.Clean(whatBeesDo);
        e.WhatBeekeeperDoes = _cleaner.Clean(whatBeekeeperDoes);
        if (Request.Form.ContainsKey(nameof(titleEn))) e.TitleEn = string.IsNullOrWhiteSpace(titleEn) ? null : titleEn.Trim();
        if (Request.Form.ContainsKey(nameof(whatBeesDoEn))) e.WhatBeesDoEn = _cleaner.Clean(whatBeesDoEn);
        if (Request.Form.ContainsKey(nameof(whatBeekeeperDoesEn))) e.WhatBeekeeperDoesEn = _cleaner.Clean(whatBeekeeperDoesEn);
        e.IsVisible = isVisible;
        if (removePhoto) e.MediaId = null;
        if (photo is { Length: > 0 })
        {
            try
            {
                var baseName = await _media.SavePhotoAsync(photo);
                var asset = baseName is null ? null : await _db.MediaAssets.FirstOrDefaultAsync(m => m.BaseName == baseName);
                if (asset is not null) e.MediaId = asset.Id;
            }
            catch (Exception ex) { TempData["Error"] = SiteText.Pick(ex.Message, "Could not upload the photo. Use a JPG, PNG or WebP up to 15 MB."); return RedirectToPage(); }
        }
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"{MonthName(e.Month)} enregistré.", $"{MonthName(e.Month)} saved.");
        return RedirectToPage();
    }
}
