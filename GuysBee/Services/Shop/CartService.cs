using System.Text.Json;
using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services.Shop;

public record CartItem(int VariantId, string Label, decimal UnitPrice, int Quantity, int WeightGrams, int? WorkshopSessionId = null)
{
    public string Key => WorkshopSessionId.HasValue ? $"w:{WorkshopSessionId.Value}" : VariantId.ToString();
    public bool IsWorkshop => WorkshopSessionId.HasValue;
    public decimal LineTotal => UnitPrice * Quantity;
}

public class CartService
{
    private const string Key = "cart-v2";
    private const string LegacyKey = "cart";
    private readonly IHttpContextAccessor _accessor;
    private readonly AppDbContext _db;

    public CartService(IHttpContextAccessor accessor, AppDbContext db)
    {
        _accessor = accessor;
        _db = db;
    }

    private ISession? Session => _accessor.HttpContext?.Session;

    private Dictionary<string, int> Read()
    {
        var json = Session?.GetString(Key);
        if (string.IsNullOrEmpty(json))
        {
            var legacy = Session?.GetString(LegacyKey);
            if (!string.IsNullOrEmpty(legacy))
            {
                try { return JsonSerializer.Deserialize<Dictionary<string, int>>(legacy) ?? new(); }
                catch (JsonException) { return new(); }
            }
            return new();
        }
        try { return JsonSerializer.Deserialize<Dictionary<string, int>>(json) ?? new(); }
        catch (JsonException) { return new(); }
    }

    private void Write(Dictionary<string, int> cart) => Session?.SetString(Key, JsonSerializer.Serialize(cart));

    public int Count => Read().Values.Sum();

    public void Add(int variantId, int quantity) => AddKey(variantId.ToString(), quantity);
    public void AddWorkshop(int sessionId, int quantity) => AddKey($"w:{sessionId}", quantity);

    private void AddKey(string key, int quantity)
    {
        var cart = Read();
        cart[key] = Math.Clamp(cart.GetValueOrDefault(key) + quantity, 1, 99);
        Write(cart);
    }

    public void SetQuantity(string key, int quantity)
    {
        var cart = Read();
        if (quantity <= 0) cart.Remove(key);
        else cart[key] = Math.Min(quantity, 99);
        Write(cart);
    }

    public void SetQuantity(int variantId, int quantity) => SetQuantity(variantId.ToString(), quantity);

    public void Clear()
    {
        Session?.Remove(Key);
        Session?.Remove(LegacyKey);
    }

    public async Task<List<CartItem>> LoadAsync()
    {
        var cart = Read();
        if (cart.Count == 0) return new();
        var result = new List<CartItem>();

        var variantIds = cart.Keys.Where(k => int.TryParse(k, out _)).Select(int.Parse).ToList();
        var variants = await _db.ProductVariants.AsNoTracking().Include(v => v.Product)
            .Where(v => variantIds.Contains(v.Id) && v.IsActive && v.Product!.IsActive && v.Stock > 0).ToListAsync();
        result.AddRange(variants.Select(v => new CartItem(v.Id, $"{v.Product!.Name} - {v.Label}", v.Price,
            Math.Min(cart[v.Id.ToString()], v.Stock), v.ShippingWeightGrams)));

        var sessionIds = cart.Keys.Where(k => k.StartsWith("w:") && int.TryParse(k[2..], out _))
            .Select(k => int.Parse(k[2..])).ToList();
        var sessions = await _db.WorkshopSessions.AsNoTracking().Include(s => s.Workshop).Include(s => s.Bookings)
            .Where(s => sessionIds.Contains(s.Id) && s.IsVisible && s.Workshop!.IsVisible && s.StartsAt > DateTime.Now).ToListAsync();
        foreach (var session in sessions)
        {
            var occupied = session.Bookings.Where(b => b.Status != WorkshopBookingStatus.Cancelled).Sum(b => b.Quantity);
            var remaining = Math.Max(0, session.Capacity - occupied);
            if (remaining <= 0) continue;
            result.Add(new CartItem(0, $"{session.Workshop!.Name} - {session.StartsAt:dd/MM/yyyy HH:mm}",
                session.Workshop.Price, Math.Min(cart[$"w:{session.Id}"], remaining), 0, session.Id));
        }

        return result.OrderBy(i => i.Label).ToList();
    }
}
