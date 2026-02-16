using O2C.Core.Enums;

namespace O2C.Core.Entities;

public class Order
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Accepted;

    // contact + shipping
    public string ContactEmail { get; set; } = string.Empty;
    public string ShippingName { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string ShippingCity { get; set; } = string.Empty;
    public string ShippingPostcode { get; set; } = string.Empty;
    public string ShippingCountry { get; set; } = string.Empty;
    public string DeliveryOption { get; set; } = "standard";

    // billing (optional, falls back to shipping)
    public string? BillingAddress { get; set; }
    public string? BillingCity { get; set; }
    public string? BillingPostcode { get; set; }
    public string? BillingCountry { get; set; }

    public string? PromoCode { get; set; }
    public decimal Subtotal { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }

    // idempotency — client sends this to prevent duplicate orders on retry
    public string IdempotencyKey { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // nav
    public AppUser Customer { get; set; } = null!;
    public ICollection<OrderLine> Lines { get; set; } = new List<OrderLine>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<Shipment> Shipments { get; set; } = new List<Shipment>();
    public ICollection<AuditEntry> AuditEntries { get; set; } = new List<AuditEntry>();
}
