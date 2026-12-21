using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages;

public class AnimationsModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly CartService _cart;
    private readonly ShopSettings _shop;

    public AnimationsModel(AppDbContext db, CartService cart, ShopSettings shop)
    {
        _db = db;
        _cart = cart;
        _shop = shop;
    }

    public List<Workshop> Workshops { get; private set; } = new();
    public bool ShopEnabled { get; private set; }

    public async Task OnGetAsync()
    {
        ShopEnabled = (await _shop.GetAsync()).Enabled;
        Workshops = await _db.Workshops.AsNoTracking().Include(w => w.Media)
            .Include(w => w.Sessions).ThenInclude(s => s.Bookings)
            .Where(w => w.IsVisible)
            .OrderBy(w => w.SortOrder).ThenBy(w => w.Id).ToListAsync();
        foreach (var workshop in Workshops)
            workshop.Sessions = workshop.Sessions.Where(s => s.IsVisible && s.StartsAt > DateTime.Now).OrderBy(s => s.StartsAt).ToList();
    }

    public async Task<IActionResult> OnPostAddAsync(int sessionId, int quantity)
    {
        if (!(await _shop.GetAsync()).Enabled) return NotFound();
        var session = await _db.WorkshopSessions.AsNoTracking().Include(s => s.Workshop).Include(s => s.Bookings)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.IsVisible && s.StartsAt > DateTime.Now && s.Workshop!.IsVisible);
        if (session is null) return NotFound();
        var occupied = session.Bookings.Where(b => b.Status != WorkshopBookingStatus.Cancelled).Sum(b => b.Quantity);
        var remaining = Math.Max(0, session.Capacity - occupied);
        if (remaining == 0 || quantity < 1 || quantity > remaining)
        {
            TempData["Error"] = "Le nombre de places demandé n’est plus disponible.";
            return RedirectToPage();
        }
        _cart.AddWorkshop(session.Id, Math.Min(quantity, remaining));
        TempData["Message"] = "Votre créneau est dans le panier. Il sera confirmé après paiement.";
        return RedirectToPage("/Panier");
    }

    public static int Remaining(WorkshopSession session) => Math.Max(0,
        session.Capacity - session.Bookings.Where(b => b.Status != WorkshopBookingStatus.Cancelled).Sum(b => b.Quantity));
}
