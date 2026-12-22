using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Parrainage;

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

    public List<SponsorshipPlan> Plans { get; private set; } = new();

    public async Task OnGetAsync() => Plans = await _db.SponsorshipPlans.AsNoTracking().Include(p => p.Media)
        .OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync();

    public async Task<IActionResult> OnPostSaveAsync(int id, string name, string? nameEn, string? subtitle, string? subtitleEn,
        string? description, string? descriptionEn, decimal monthlyPrice, decimal? yearlyPrice,
        string benefits, string? benefitsEn, bool isFeatured, bool isVisible, IFormFile? photo, bool removePhoto)
    {
        var plan = await _db.SponsorshipPlans.FindAsync(id);
        if (plan is null) return NotFound();
        if (string.IsNullOrWhiteSpace(name) || monthlyPrice < 0)
        {
            TempData["Error"] = SiteText.Pick("Le nom et un prix mensuel valide sont obligatoires.", "Enter a name and a valid monthly price.");
            return RedirectToPage();
        }

        plan.Name = name.Trim();
        plan.NameEn = NullIfWhite(nameEn);
        plan.Subtitle = subtitle?.Trim() ?? "";
        plan.SubtitleEn = NullIfWhite(subtitleEn);
        plan.Description = _cleaner.Clean(description);
        plan.DescriptionEn = NullIfWhite(descriptionEn) is { } en ? _cleaner.Clean(en) : null;
        plan.MonthlyPrice = monthlyPrice;
        plan.YearlyPrice = yearlyPrice;
        plan.Benefits = benefits.Trim();
        plan.BenefitsEn = NullIfWhite(benefitsEn);
        plan.IsFeatured = isFeatured;
        plan.IsVisible = isVisible;

        if (removePhoto) plan.MediaId = null;
        if (photo is { Length: > 0 })
        {
            try
            {
                var baseName = await _media.SavePhotoAsync(photo);
                plan.MediaId = baseName is null ? plan.MediaId : await _db.MediaAssets.Where(m => m.BaseName == baseName).Select(m => (int?)m.Id).FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                TempData["Error"] = SiteText.Pick(ex.Message, "Could not upload the photo. Use a JPG, PNG or WebP up to 15 MB.");
                return RedirectToPage();
            }
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"La formule « {plan.Name} » est enregistrée.", $"Plan ‘{SiteText.Pick(plan.Name, plan.NameEn)}’ saved.");
        return RedirectToPage();
    }

    private static string? NullIfWhite(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
