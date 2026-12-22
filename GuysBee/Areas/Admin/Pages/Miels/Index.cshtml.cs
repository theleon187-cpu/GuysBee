using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Miels;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IHtmlCleaner _cleaner;
    public IndexModel(AppDbContext db, IHtmlCleaner cleaner) { _db = db; _cleaner = cleaner; }

    public List<Product> Products { get; private set; } = new();
    public List<MediaAsset> Medias { get; private set; } = new();

    public List<Category> Categories { get; private set; } = new();

    public async Task<IActionResult> OnPostSaveCategoryAsync(int id, string name, string? description, string? menuLabel,
        string? nameEn, string? descriptionEn)
    {
        var c = await _db.Categories.FindAsync(id);
        if (c is null) return NotFound();
        TempData["EditedCategoryId"] = id;
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = SiteText.Pick("Le libellé de la gamme est obligatoire.", "Enter a name for the range.");
            return RedirectToPage();
        }
        c.Name = name.Trim();
        c.Description = description?.Trim();
        c.NameEn = nameEn?.Trim();
        c.DescriptionEn = descriptionEn?.Trim();
        c.MenuLabel = string.IsNullOrWhiteSpace(menuLabel) ? null : menuLabel.Trim();
        await _db.SaveChangesAsync();
        await SyncMenuAsync(c);
        TempData["Message"] = SiteText.Pick($"Gamme « {c.Name} » enregistrée.", $"Range ‘{SiteText.Pick(c.Name, c.NameEn)}’ saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMoveCategoryAsync(int id, int direction)
    {
        var list = await _db.Categories.OrderBy(c => c.SortOrder).ThenBy(c => c.Id).ToListAsync();
        var i = list.FindIndex(c => c.Id == id);
        var j = i + direction;
        if (i >= 0 && j >= 0 && j < list.Count) (list[i], list[j]) = (list[j], list[i]);
        for (var k = 0; k < list.Count; k++) list[k].SortOrder = k + 1;
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteCategoryAsync(int id)
    {
        var c = await _db.Categories.FindAsync(id);
        if (c is null) return RedirectToPage();
        if (await _db.Products.AnyAsync(p => p.CategoryId == id))
        {
            TempData["Error"] = SiteText.Pick("Cette gamme contient encore des produits : changez leur gamme avant de la supprimer.", "This range still contains products. Move them to another range before deleting it.");
            return RedirectToPage();
        }
        _db.Categories.Remove(c);
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Gamme supprimée.", "Range deleted.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddCategoryMenuAsync(int id)
    {
        var c = await _db.Categories.FindAsync(id);
        if (c is null) return NotFound();
        var url = "/Produits?gamme=" + c.Slug;
        if (await _db.MenuItems.AnyAsync(m => m.Url == url && !m.IsFooter))
        {
            TempData["Error"] = SiteText.Pick("Cette gamme est déjà dans le menu.", "This range is already in the menu.");
            return RedirectToPage();
        }
        var max = await _db.MenuItems.Where(m => !m.IsFooter).Select(m => (int?)m.SortOrder).MaxAsync() ?? 0;
        _db.MenuItems.Add(new MenuItem { Label = c.Name, Url = url, SortOrder = max + 1 });
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"« {c.Name} » ajouté au menu. Vous pouvez le déplacer dans Menu du site.",
            $"‘{SiteText.Pick(c.Name, c.NameEn)}’ added to the menu. You can move it in the site menu settings.");
        return RedirectToPage();
    }

    private async Task SyncMenuAsync(Category c)
    {
        var url = "/Produits?gamme=" + c.Slug;
        var item = await _db.MenuItems.FirstOrDefaultAsync(m => m.Url == url && !m.IsFooter);
        var label = c.MenuLabel?.Trim();
        if (string.IsNullOrEmpty(label))
        {
            if (item is not null) _db.MenuItems.Remove(item);
        }
        else if (item is null)
        {
            var max = await _db.MenuItems.Where(m => !m.IsFooter).Select(m => (int?)m.SortOrder).MaxAsync() ?? 0;
            _db.MenuItems.Add(new MenuItem { Label = label, Url = url, SortOrder = max + 1 });
        }
        else item.Label = label;
        await _db.SaveChangesAsync();
    }

    public async Task<IActionResult> OnPostAddCategoryAsync(string name, string? menuLabel, string? description, string? nameEn, string? descriptionEn)
    {
        TempData["EditedCategoryId"] = 0;
        name = name?.Trim() ?? "";
        if (name.Length == 0)
        {
            TempData["Error"] = SiteText.Pick("Indiquez le nom de la gamme.", "Enter a name for the range.");
            return RedirectToPage();
        }
        var slug = TextTools.Slugify(name);
        if (slug.Length == 0 || await _db.Categories.AnyAsync(c => c.Slug == slug))
        {
            TempData["Error"] = SiteText.Pick("Cette gamme existe déjà.", "This range already exists.");
            return RedirectToPage();
        }
        var max = await _db.Categories.Select(c => (int?)c.SortOrder).MaxAsync() ?? 0;
        var cat = new Category
        {
            Name = name,
            NameEn = nameEn?.Trim(),
            Description = description?.Trim(),
            DescriptionEn = descriptionEn?.Trim(),
            Slug = slug,
            SortOrder = max + 1,
            MenuLabel = string.IsNullOrWhiteSpace(menuLabel) ? null : menuLabel.Trim()
        };
        _db.Categories.Add(cat);
        await _db.SaveChangesAsync();
        await SyncMenuAsync(cat);
        TempData["Message"] = SiteText.Pick($"Gamme « {name} » ajoutée.", $"Range ‘{SiteText.Pick(cat.Name, cat.NameEn)}’ added.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddProductAsync(string name, string shortDescription, int? categoryId, string? variantLabel, decimal price, int weight,
        string? nameEn, string? shortDescriptionEn, string? longDescriptionEn, string? variantLabelEn)
    {
        name = name?.Trim() ?? "";
        if (name.Length == 0 || string.IsNullOrWhiteSpace(shortDescription) || price < 0 || weight < 0)
        {
            TempData["Error"] = SiteText.Pick("Le nom, la description courte et un prix valide sont obligatoires.", "Enter a name, a short description and a valid price.");
            return RedirectToPage();
        }
        var baseSlug = TextTools.Slugify(name);
        if (baseSlug.Length == 0) baseSlug = "produit";
        var slug = baseSlug;
        for (var n = 2; await _db.Products.AnyAsync(x => x.Slug == slug); n++) slug = $"{baseSlug}-{n}";
        var max = await _db.Products.Select(x => (int?)x.SortOrder).MaxAsync() ?? 0;
        var p = new Product
        {
            Name = name,
            NameEn = nameEn?.Trim(),
            Slug = slug,
            ShortDescription = shortDescription.Trim(),
            ShortDescriptionEn = shortDescriptionEn?.Trim(),
            LongDescriptionEn = string.IsNullOrWhiteSpace(longDescriptionEn) ? null : _cleaner.Clean(longDescriptionEn),
            CategoryId = categoryId,
            IsActive = false,
            SortOrder = max + 1
        };
        p.Variants.Add(new ProductVariant
        {
            Label = string.IsNullOrWhiteSpace(variantLabel) ? "Unité" : variantLabel.Trim(),
            LabelEn = variantLabelEn?.Trim(),
            Price = price,
            ShippingWeightGrams = weight,
            Stock = 0
        });
        _db.Products.Add(p);
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"« {name} » créé (masqué, stock à 0). Complétez-le puis cochez « Visible sur le site ».",
            $"‘{SiteText.Pick(p.Name, p.NameEn)}’ was created with zero stock and is hidden. Complete its details, then select ‘Visible on the website’.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddVariantAsync(int productId, string label, decimal price, int weight, string? labelEn)
    {
        if (string.IsNullOrWhiteSpace(label) || price < 0 || weight < 0 || !await _db.Products.AnyAsync(x => x.Id == productId))
        {
            TempData["Error"] = SiteText.Pick("Indiquez un nom de pot et un prix valide.", "Enter a size name and a valid price.");
            return RedirectToPage();
        }
        _db.ProductVariants.Add(new ProductVariant { ProductId = productId, Label = label.Trim(), LabelEn = labelEn?.Trim(), Price = price, ShippingWeightGrams = weight });
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick("Format ajouté.", "Size added.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSetCategoryAsync(int id, int? categoryId)
    {
        var p = await _db.Products.FindAsync(id);
        if (p is null) return NotFound();
        if (categoryId is not null && !await _db.Categories.AnyAsync(c => c.Id == categoryId))
        {
            TempData["Error"] = SiteText.Pick("Cette gamme n'existe plus.", "This range no longer exists.");
            return RedirectToPage();
        }
        p.CategoryId = categoryId;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"Gamme de « {p.Name} » enregistrée.", $"Range saved for ‘{SiteText.Pick(p.Name, p.NameEn)}’.");
        return RedirectToPage();
    }

    public async Task OnGetAsync()
    {
        Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
        Products = await _db.Products.AsNoTracking().Include(p => p.Variants).OrderBy(p => p.SortOrder).ToListAsync();
        Medias = await _db.MediaAssets.AsNoTracking().OrderBy(m => m.SortOrder).ToListAsync();
    }

    public async Task<IActionResult> OnPostSaveProductAsync(int id, string name, string shortDescription,
        string? longDescription, string? origin, string? usageTips, bool isActive, int? mainMediaId,
        string? nameEn, string? shortDescriptionEn, string? longDescriptionEn, string? originEn, string? usageTipsEn)
    {
        var p = await _db.Products.FindAsync(id);
        if (p is null) return NotFound();
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(shortDescription))
        {
            TempData["Error"] = SiteText.Pick("Le nom et la description courte sont obligatoires.", "Enter a name and a short description.");
            return RedirectToPage();
        }
        if (mainMediaId is not null && !await _db.MediaAssets.AnyAsync(m => m.Id == mainMediaId))
        {
            TempData["Error"] = SiteText.Pick("La photo choisie n'existe plus.", "The selected photo no longer exists.");
            return RedirectToPage();
        }
        p.Name = name.Trim();
        p.ShortDescription = shortDescription.Trim();
        p.LongDescription = string.IsNullOrWhiteSpace(longDescription) ? null : _cleaner.Clean(longDescription);
        p.NameEn = nameEn?.Trim();
        p.ShortDescriptionEn = shortDescriptionEn?.Trim();
        p.LongDescriptionEn = string.IsNullOrWhiteSpace(longDescriptionEn) ? null : _cleaner.Clean(longDescriptionEn);
        p.OriginEn = originEn?.Trim();
        p.UsageTipsEn = string.IsNullOrWhiteSpace(usageTipsEn) ? null : _cleaner.Clean(usageTipsEn);
        p.Origin = origin?.Trim();
        p.UsageTips = string.IsNullOrWhiteSpace(usageTips) ? null : _cleaner.Clean(usageTips);
        p.IsActive = isActive;
        p.MainMediaId = mainMediaId;
        p.UpdatedUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"« {p.Name} » enregistré.", $"‘{SiteText.Pick(p.Name, p.NameEn)}’ saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveVariantAsync(int id, decimal price, int stock, int weight, bool isActive, string? labelEn)
    {
        var v = await _db.ProductVariants.FindAsync(id);
        if (v is null) return NotFound();
        if (price < 0 || stock < 0 || weight < 0)
        {
            TempData["Error"] = SiteText.Pick("Les valeurs ne peuvent pas être négatives.", "Values cannot be negative.");
            return RedirectToPage();
        }
        v.Price = price;
        v.LabelEn = labelEn?.Trim();
        v.Stock = stock;
        v.ShippingWeightGrams = weight;
        v.IsActive = isActive;
        await _db.SaveChangesAsync();
        TempData["Message"] = SiteText.Pick($"« {v.Label} » enregistré.", $"‘{SiteText.Pick(v.Label, v.LabelEn)}’ saved.");
        return RedirectToPage();
    }
}
