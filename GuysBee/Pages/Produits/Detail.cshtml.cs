using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages.Produits;

public class DetailModel : PageModel
{
    private readonly AppDbContext _db;
    public DetailModel(AppDbContext db) => _db = db;

    public Product Product { get; private set; } = null!;

    public async Task<IActionResult> OnPostNotifyAsync(string slug, string email)
    {
        var product = await _db.Products.AsNoTracking().Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);
        if (product is null) return NotFound();

        email = email?.Trim() ?? "";
        try
        {
            var validator = new System.ComponentModel.DataAnnotations.EmailAddressAttribute();
            if (!validator.IsValid(email))
            {
                TempData["Error"] = "Merci d’indiquer une adresse e-mail valide.";
                return RedirectToPage(new { slug });
            }

            _db.ContactMessages.Add(new ContactMessage
            {
                Name = "Demande de disponibilité",
                Email = email,
                Subject = $"Produit attendu : {product.Name}",
                Body = $"Le client souhaite être informé dès que « {product.Name} » est de nouveau disponible.",
                IsRead = false,
                CreatedUtc = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            TempData["Message"] = "Votre demande est enregistrée. Vous serez informé dès la disponibilité du produit.";
            return RedirectToPage(new { slug });
        }
        catch
        {
            TempData["Error"] = "Impossible d’enregistrer votre demande pour le moment.";
            return RedirectToPage(new { slug });
        }
    }

    public async Task<IActionResult> OnGetAsync(string slug)
    {
        var product = await _db.Products.AsNoTracking().Include(p => p.Variants).Include(p => p.MainMedia)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);
        if (product is null) return NotFound();
        Product = product;
        return Page();
    }
}
