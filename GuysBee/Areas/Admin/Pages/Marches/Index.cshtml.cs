using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Marches;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly MediaService _media;
    public IndexModel(AppDbContext db, MediaService media) { _db = db; _media = media; }

    public List<MarketEvent> Events { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var list = await _db.MarketEvents.AsNoTracking().ToListAsync();
        Events = list.OrderBy(e => WeekDays.SortKey(e.DaysMask)).ThenBy(e => e.Title).ToList();
    }

    public async Task<IActionResult> OnPostSaveAsync(int id, string title, int[]? weekDays, string? hours, string? place, string? mapUrl,
        string? details, bool isVisible, IFormFile? photo, bool removePhoto, [FromServices] GeoLocator geo)
    {
        var mask = WeekDays.ToMask(weekDays);
        if (string.IsNullOrWhiteSpace(title) || mask == 0)
        {
            TempData["Error"] = SiteText.Pick("Le titre et au moins un jour de la semaine sont obligatoires.", "Enter a title and select at least one day.");
            return RedirectToPage();
        }
        MarketEvent? e;
        if (id == 0)
        {
            e = new MarketEvent();
            _db.MarketEvents.Add(e);
        }
        else
        {
            e = await _db.MarketEvents.FindAsync(id);
            if (e is null) return NotFound();
        }
        e.Title = title.Trim();
        e.DaysMask = mask;
        e.WeekDay = WeekDays.FirstDay(mask);
        e.Hours = hours?.Trim();
        e.Place = place?.Trim();
        e.MapUrl = MapLinks.Clean(mapUrl);
        var spot = await geo.LocateAsync(e.MapUrl, e.Place);
        e.Latitude = spot?.Lat;
        e.Longitude = spot?.Lng;
        if (removePhoto) e.PhotoBaseName = null;
        if (photo is { Length: > 0 })
        {
            try { e.PhotoBaseName = await _media.SavePhotoAsync(photo) ?? e.PhotoBaseName; }
            catch (Exception ex) { TempData["Error"] = SiteText.Pick(ex.Message, "Could not upload the photo. Use a JPG, PNG or WebP up to 15 MB."); return RedirectToPage(); }
        }
        e.Details = details?.Trim();
        e.IsVisible = isVisible;
        await _db.SaveChangesAsync();
        TempData["Message"] = spot is null
            ? SiteText.Pick("Rendez-vous enregistré, mais introuvable sur la carte : précisez le lieu (ville) ou collez un lien Google Maps.", "Market event saved but not found on the map. Add the town to the location or paste a Google Maps link.")
            : SiteText.Pick("Rendez-vous enregistré et placé sur la carte.", "Market event saved and added to the map.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostLocateAllAsync([FromServices] GeoLocator geo)
    {
        await geo.FillMissingAsync(_db);
        TempData["Message"] = SiteText.Pick("Les marchés ont été placés sur la carte quand leur lieu a été trouvé.", "Markets with a matching location were added to the map.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var e = await _db.MarketEvents.FindAsync(id);
        if (e is not null)
        {
            _db.MarketEvents.Remove(e);
            await _db.SaveChangesAsync();
            TempData["Message"] = SiteText.Pick("Rendez-vous supprimé.", "Market event deleted.");
        }
        return RedirectToPage();
    }
}
