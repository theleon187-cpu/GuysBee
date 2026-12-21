namespace GuysBee.Data.Entities;

public class Workshop
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? NameEn { get; set; }
    public string Description { get; set; } = "";
    public string? DescriptionEn { get; set; }
    public string Conditions { get; set; } = "";
    public string? ConditionsEn { get; set; }
    public bool RequiresSuit { get; set; }
    public decimal Price { get; set; }
    public int? MediaId { get; set; }
    public MediaAsset? Media { get; set; }
    public bool IsVisible { get; set; } = true;
    public int SortOrder { get; set; }
    public List<WorkshopSession> Sessions { get; set; } = new();
}

public class WorkshopSession
{
    public int Id { get; set; }
    public int WorkshopId { get; set; }
    public Workshop? Workshop { get; set; }
    public DateTime StartsAt { get; set; }
    public int DurationMinutes { get; set; } = 60;
    public int Capacity { get; set; } = 8;
    public string? Location { get; set; }
    public string? SpecificConditions { get; set; }
    public bool IsVisible { get; set; } = true;
    public List<WorkshopBooking> Bookings { get; set; } = new();
}

public enum WorkshopBookingStatus { Pending = 0, Confirmed = 1, Cancelled = 2 }

public class WorkshopBooking
{
    public int Id { get; set; }
    public int WorkshopSessionId { get; set; }
    public WorkshopSession? WorkshopSession { get; set; }
    public int? OrderId { get; set; }
    public Order? Order { get; set; }
    public int? OrderLineId { get; set; }
    public OrderLine? OrderLine { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public string? CustomerPhone { get; set; }
    public int Quantity { get; set; } = 1;
    public WorkshopBookingStatus Status { get; set; } = WorkshopBookingStatus.Pending;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
