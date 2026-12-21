using System.Security.Claims;
using GuysBee.Data;
using GuysBee.Data.Entities;
using GuysBee.Services.Shop;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages.Commande;

public class ConfirmationModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ShopSettings _shop;
    private readonly IntegrationSettings _integrations;
    private readonly PayPalCheckoutService _paypal;

    public ConfirmationModel(AppDbContext db, ShopSettings shop, IntegrationSettings integrations, PayPalCheckoutService paypal)
    {
        _db = db;
        _shop = shop;
        _integrations = integrations;
        _paypal = paypal;
    }

    public Order Order { get; private set; } = null!;
    public bool HistoryEnabled { get; private set; }
    public PayPalSettings PayPal { get; private set; } = new();
    public bool CanPay => PayPal.Enabled && PayPal.IsConfigured && Order.Status == OrderStatus.Pending;

    public async Task<IActionResult> OnGetAsync(string number)
    {
        var config = await _shop.GetAsync();
        if (!config.Enabled) return NotFound();
        var order = await FindAccessibleOrderAsync(number);
        if (order is null) return NotFound();
        Order = order;
        HistoryEnabled = config.HistoryEnabled;
        PayPal = await _integrations.GetPayPalAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreatePayPalAsync(string number)
    {
        var order = await FindAccessibleOrderAsync(number);
        if (order is null) return NotFound();
        if (order.Status != OrderStatus.Pending) return BadRequest(new { error = "Cette commande est déjà traitée." });
        var created = await _paypal.CreateAsync(order.Number, order.Total, HttpContext.RequestAborted);
        if (created is null) return BadRequest(new { error = "Le paiement PayPal n’est pas disponible." });
        order.PayPalOrderId = created.Id;
        await _db.SaveChangesAsync();
        return new JsonResult(new { id = created.Id });
    }

    public async Task<IActionResult> OnPostCapturePayPalAsync(string number, string paypalOrderId)
    {
        var order = await FindAccessibleOrderAsync(number);
        if (order is null) return NotFound();
        if (order.Status != OrderStatus.Pending || order.PayPalOrderId != paypalOrderId)
            return BadRequest(new { error = "Le paiement ne correspond pas à la commande." });
        var capture = await _paypal.CaptureAsync(paypalOrderId, HttpContext.RequestAborted);
        var settings = await _integrations.GetPayPalAsync();
        if (!capture.Success || capture.Amount != order.Total || !string.Equals(capture.Currency, settings.Currency, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = capture.Error ?? "Le montant ou la devise du paiement est incorrect." });

        await using var transaction = await _db.Database.BeginTransactionAsync(HttpContext.RequestAborted);
        var liveOrder = await _db.Orders.FirstOrDefaultAsync(o => o.Id == order.Id && o.Status == OrderStatus.Pending, HttpContext.RequestAborted);
        if (liveOrder is null)
        {
            await transaction.RollbackAsync(HttpContext.RequestAborted);
            return BadRequest(new { error = "Cette commande est déjà traitée." });
        }

        var bookings = await _db.WorkshopBookings.Include(b => b.WorkshopSession)
            .Where(b => b.OrderId == liveOrder.Id)
            .ToListAsync(HttpContext.RequestAborted);
        foreach (var group in bookings.GroupBy(b => b.WorkshopSessionId))
        {
            var session = await _db.WorkshopSessions.Include(s => s.Bookings)
                .FirstOrDefaultAsync(s => s.Id == group.Key, HttpContext.RequestAborted);
            if (session is null)
            {
                await transaction.RollbackAsync(HttpContext.RequestAborted);
                return BadRequest(new { error = "Une séance réservée n’est plus disponible." });
            }

            var occupiedByOthers = session.Bookings
                .Where(b => b.Status != WorkshopBookingStatus.Cancelled && b.OrderId != liveOrder.Id)
                .Sum(b => b.Quantity);
            var bookedOnThisOrder = group.Sum(b => b.Quantity);
            if (occupiedByOthers + bookedOnThisOrder > session.Capacity)
            {
                await transaction.RollbackAsync(HttpContext.RequestAborted);
                return BadRequest(new { error = "Les places pour cette séance viennent d’être complétées." });
            }
        }

        liveOrder.Status = OrderStatus.Paid;
        liveOrder.PaidUtc = DateTime.UtcNow;
        liveOrder.PayPalCaptureId = capture.CaptureId;
        foreach (var booking in bookings) booking.Status = WorkshopBookingStatus.Confirmed;
        await _db.SaveChangesAsync(HttpContext.RequestAborted);
        await transaction.CommitAsync(HttpContext.RequestAborted);
        return new JsonResult(new { status = "paid", number = liveOrder.Number });
    }

    private async Task<Order?> FindAccessibleOrderAsync(string number)
    {
        var order = await _db.Orders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Number == number);
        if (order is null) return null;
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var justOrdered = TempData.Peek("OrderNumber") as string == number;
        return justOrdered || (uid is not null && order.UserId == uid) ? order : null;
    }
}
