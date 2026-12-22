using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    public List<HomeSection> Sections { get; private set; } = new();
    public List<Product> Products { get; private set; } = new();
    public HiveCalendarEntry? CurrentMonth { get; private set; }
    public MediaAsset? HeroMedia { get; private set; }
    public List<MediaAsset> HeroMedias { get; private set; } = new();
    public List<MediaAsset> GalleryTeaser { get; private set; } = new();
    public string FarmLocation { get; private set; } = "";
    public string? FarmPageSlug { get; private set; }

    public async Task OnGetAsync()
    {
        Sections = await _db.HomeSections.AsNoTracking().Include(s => s.Media)
            .Where(s => s.IsVisible && s.Kind != "Etapes").OrderBy(s => s.SortOrder).ToListAsync();

        Products = await _db.Products.AsNoTracking().Include(p => p.Variants).Include(p => p.MainMedia).Include(p => p.Category)
            .Where(p => p.IsActive).OrderBy(p => p.SortOrder).ToListAsync();

        var month = DateTime.Now.Month;
        CurrentMonth = await _db.HiveCalendarEntries.AsNoTracking().Include(c => c.Media)
            .FirstOrDefaultAsync(c => c.Month == month && c.IsVisible);

        GalleryTeaser = await _db.MediaAssets.AsNoTracking()
            .Where(m => m.Status == MediaStatus.Published).OrderBy(m => m.SortOrder).Take(6).ToListAsync();

        var hero = Sections.FirstOrDefault(s => s.Kind == "Hero");
        if (hero is not null)
        {
            var location = await _db.SiteSettings.AsNoTracking()
                .Where(s => s.Key == "business.city" || s.Key == "business.postalCode")
                .ToDictionaryAsync(s => s.Key, s => s.Value);
            var city = location.GetValueOrDefault("business.city");
            var postalCode = location.GetValueOrDefault("business.postalCode");
            if (!string.IsNullOrWhiteSpace(city))
                FarmLocation = string.IsNullOrWhiteSpace(postalCode) ? city : $"{city} ({postalCode})";

            FarmPageSlug = await _db.ContentPages.AsNoTracking()
                .Where(p => p.Key == "histoire" && p.IsPublished && p.Slug != "")
                .Select(p => p.Slug)
                .FirstOrDefaultAsync();
        }

        HeroMedias = await _db.MediaAssets.AsNoTracking()
            .Where(m => m.Status == MediaStatus.Published && m.Kind == MediaKind.Image && m.ShowInHero)
            .OrderBy(m => m.SortOrder).ToListAsync();
        if (HeroMedias.Count == 0)
        {
            var fallback = (hero?.Media is { Status: MediaStatus.Published, Kind: MediaKind.Image } photo ? photo : null)
                ?? await _db.MediaAssets.AsNoTracking()
                .Where(m => m.Status == MediaStatus.Published && m.Kind == MediaKind.Image).OrderBy(m => m.SortOrder).FirstOrDefaultAsync();
            if (fallback is not null) HeroMedias.Add(fallback);
        }
        HeroMedia = HeroMedias.FirstOrDefault();
    }
}
