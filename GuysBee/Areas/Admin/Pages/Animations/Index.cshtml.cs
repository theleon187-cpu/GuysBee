using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Animations;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly MediaService _media;
    private readonly IHtmlCleaner _cleaner;

    public IndexModel(AppDbContext db, MediaService media, IHtmlCleaner cleaner)
    {
        _db = db;
        _media = media;
        _cleaner = cleaner;
    }

    public List<Workshop> Workshops { get; private set; } = new();
    public List<WorkshopSession> Upcoming { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Workshops = await _db.Workshops.AsNoTracking().Include(w => w.Media).OrderBy(w => w.SortOrder).ToListAsync();
        Upcoming = await _db.WorkshopSessions.AsNoTracking().Include(s => s.Workshop).Include(s => s.Bookings)
            .Where(s => s.StartsAt >= DateTime.Today.AddDays(-1)).OrderBy(s => s.StartsAt).ToListAsync();
    }

    public async Task<IActionResult> OnPostSaveWorkshopAsync(int id, string name, string? nameEn, string? description,
        string? descriptionEn, string? conditions, string? conditionsEn, decimal price, bool requiresSuit,
        bool isVisible, IFormFile? photo, bool removePhoto)
    {
        var workshop = await _db.Workshops.FindAsync(id);
        if (workshop is null) return NotFound();
        if (string.IsNullOrWhiteSpace(name) || price < 0)
        {
            TempData["Error"] = SiteText.Pick("Le nom et le tarif sont obligatoires.", "Enter a name and a valid price.");
            return RedirectToPage();
        }
        workshop.Name = name.Trim();
        workshop.NameEn = NullIfWhite(nameEn);
        workshop.Description = _cleaner.Clean(description);
        workshop.DescriptionEn = NullIfWhite(descriptionEn) is { } den ? _cleaner.Clean(den) : null;
        workshop.Conditions = conditions?.Trim() ?? "";
        workshop.ConditionsEn = NullIfWhite(conditionsEn);
        workshop.Price = price;
        workshop.RequiresSuit = requiresSuit;
        workshop.IsVisible = isVisible;
        if (removePhoto) workshop.MediaId = null;
        if (photo is { Length: > 0 })
        {
            try
            {
                var baseName = await _media.SavePhotoAsync(photo);
                workshop.MediaId = await _db.MediaAssets.Where(m => m.BaseName == baseName).Select(m => (int?)m.Id).FirstOrDefaultAsync();
            }
            catch (Exception ex) { TempData["Error"] = SiteText.Pick(ex.Message, "Could not upload the photo. Use a JPG, PNG or WebP up to 15 MB."); return RedirectToPage(); }
        }
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Animation enregistrée.", "Workshop saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddWorkshopAsync()
    {
        var order = (await _db.Workshops.MaxAsync(w => (int?)w.SortOrder) ?? 0) + 1;
        _db.Workshops.Add(new Workshop { Name = "Nouvelle animation", Description = "Décrivez cette animation.", Conditions = "Durée, tenue conseillée, accès et conditions pratiques.", Price = 12m, SortOrder = order });
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddSessionAsync(int workshopId, DateTime startsAt, int durationMinutes, int capacity, string? location, string? specificConditions)
    {
        if (!await _db.Workshops.AnyAsync(w => w.Id == workshopId)) return NotFound();
        if (startsAt <= DateTime.Now || durationMinutes < 15 || capacity < 1)
        {
            TempData["Error"] = SiteText.Pick("Choisissez une date future, une durée et une capacité valides.", "Choose a future date, at least 15 minutes and at least one place.");
            return RedirectToPage();
        }
        _db.WorkshopSessions.Add(new WorkshopSession { WorkshopId = workshopId, StartsAt = startsAt, DurationMinutes = durationMinutes, Capacity = capacity, Location = NullIfWhite(location), SpecificConditions = NullIfWhite(specificConditions) });
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Créneau ajouté au calendrier.", "Session added to the calendar.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteWorkshopAsync(int id)
    {
        var workshop = await _db.Workshops.Include(w => w.Sessions).ThenInclude(s => s.Bookings)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (workshop is null) return NotFound();
        if (workshop.Sessions.Any(s => s.Bookings.Count > 0))
        {
            TempData["Error"] = SiteText.Pick("Cette animation possède des inscriptions. Masquez-la plutôt que de la supprimer.", "This workshop has bookings. Hide it instead of deleting it.");
            return RedirectToPage();
        }
        _db.Workshops.Remove(workshop);
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Animation supprimée.", "Workshop deleted.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleSessionAsync(int id)
    {
        var session = await _db.WorkshopSessions.FindAsync(id);
        if (session is null) return NotFound();
        session.IsVisible = !session.IsVisible;
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteSessionAsync(int id)
    {
        var session = await _db.WorkshopSessions.Include(s => s.Bookings).FirstOrDefaultAsync(s => s.Id == id);
        if (session is null) return NotFound();
        if (session.Bookings.Count > 0)
        {
            TempData["Error"] = SiteText.Pick("Ce créneau possède des inscriptions. Masquez-le plutôt que de le supprimer.", "This session has bookings. Hide it instead of deleting it.");
            return RedirectToPage();
        }
        _db.WorkshopSessions.Remove(session);
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public static int Occupied(WorkshopSession session) => session.Bookings.Where(b => b.Status != WorkshopBookingStatus.Cancelled).Sum(b => b.Quantity);
    private static string? NullIfWhite(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
