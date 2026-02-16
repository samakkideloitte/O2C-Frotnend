using O2C.Core.Enums;

namespace O2C.Core.Entities;

public class Shipment
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
    public string Carrier { get; set; } = string.Empty;
    public ShipmentStatus Status { get; set; } = ShipmentStatus.Pending;

    public string ShipToAddress { get; set; } = string.Empty;
    public string ShipToCity { get; set; } = string.Empty;
    public string ShipToPostcode { get; set; } = string.Empty;
    public string ShipToCountry { get; set; } = string.Empty;

    public DateTime? ShippedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // nav
    public Order Order { get; set; } = null!;
    public ICollection<ShipmentEvent> Events { get; set; } = new List<ShipmentEvent>();
}
