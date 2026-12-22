using System.ComponentModel.DataAnnotations;
using GuysBee.Data;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Textes;

public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IHtmlCleaner _cleaner;

    public EditModel(AppDbContext db, IHtmlCleaner cleaner)
    {
        _db = db;
        _cleaner = cleaner;
    }

    [BindProperty] public InputModel Input { get; set; } = new();
    public string Slug { get; private set; } = "";
    public string PublicUrl => Slug == "prestations" ? "/Prestations" : "/p/" + Slug;
    public string? HeroBaseName { get; private set; }
    public bool HasHero => HeroBaseName is not null;

    public class InputModel
    {
        public int Id { get; set; }

        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.RequiredTitle))]
        [StringLength(150, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.MaxLength))]
        public string Title { get; set; } = "";

        [StringLength(150, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.MaxLength))]
        public string? TitleEn { get; set; }

        [StringLength(300, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.MaxLength))]
        public string? MetaDescription { get; set; }

        [StringLength(300, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.MaxLength))]
        public string? MetaDescriptionEn { get; set; }

        public string? BodyHtml { get; set; }
        public string? BodyHtmlEn { get; set; }
        public bool IsPublished { get; set; } = true;
    }

    public static class ValidationText
    {
        public static string RequiredTitle => SiteText.Pick("Le titre français est obligatoire.", "The French title is required.");
        public static string MaxLength => SiteText.Pick("Ce champ est limité à {1} caractères.", "This field is limited to {1} characters.");
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var p = await _db.ContentPages.Include(x => x.HeroMedia).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        Slug = p.Slug;
        HeroBaseName = p.HeroMedia?.BaseName;
        Input = new InputModel
        {
            Id = p.Id,
            Title = p.Title,
            TitleEn = p.TitleEn,
            MetaDescription = p.MetaDescription,
            MetaDescriptionEn = p.MetaDescriptionEn,
            BodyHtml = p.BodyHtml,
            BodyHtmlEn = p.BodyHtmlEn,
            IsPublished = p.IsPublished
        };
        return Page();
    }

    public async Task<IActionResult> OnPostImageAsync(IFormFile? file, [FromServices] MediaService media)
    {
        if (file is not { Length: > 0 }) return BadRequest(new { error = SiteText.Pick("Aucune photo reçue.", "No photo received.") });
        try
        {
            var baseName = await media.SavePhotoAsync(file);
            return baseName is null
                ? BadRequest(new { error = SiteText.Pick("Photo illisible.", "The photo could not be read.") })
                : new JsonResult(new { location = MediaUrls.Src(baseName, 1200) });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    public async Task<IActionResult> OnPostAsync(IFormFile? heroPhoto, bool removeHero, [FromServices] MediaService media)
    {
        var p = await _db.ContentPages.Include(x => x.HeroMedia).FirstOrDefaultAsync(x => x.Id == Input.Id);
        if (p is null) return NotFound();
        Slug = p.Slug;
        HeroBaseName = p.HeroMedia?.BaseName;
        if (!ModelState.IsValid) return Page();

        if (removeHero) p.HeroMediaId = null;
        if (heroPhoto is { Length: > 0 })
        {
            try
            {
                var baseName = await media.SavePhotoAsync(heroPhoto);
                var asset = baseName is null ? null : await _db.MediaAssets.FirstOrDefaultAsync(m => m.BaseName == baseName);
                if (asset is not null) p.HeroMediaId = asset.Id;
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return Page();
            }
        }

        p.Title = Input.Title.Trim();
        p.TitleEn = string.IsNullOrWhiteSpace(Input.TitleEn) ? null : Input.TitleEn.Trim();
        p.MetaDescription = Input.MetaDescription?.Trim();
        p.MetaDescriptionEn = string.IsNullOrWhiteSpace(Input.MetaDescriptionEn) ? null : Input.MetaDescriptionEn.Trim();
        p.BodyHtml = _cleaner.Clean(Input.BodyHtml);
        p.BodyHtmlEn = string.IsNullOrWhiteSpace(Input.BodyHtmlEn) ? null : _cleaner.Clean(Input.BodyHtmlEn);
        p.IsPublished = Input.IsPublished;
        p.UpdatedUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Message"] = SiteText.Pick("Page enregistrée.", "Page saved.");
        return RedirectToPage("Index");
    }
}
