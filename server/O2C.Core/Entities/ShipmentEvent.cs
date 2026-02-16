using O2C.Core.Enums;

namespace O2C.Core.Entities;

public class ShipmentEvent
{
    public Guid Id { get; set; }
    public Guid ShipmentId { get; set; }
    public ShipmentStatus Status { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Location { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    // nav
    public Shipment Shipment { get; set; } = null!;
}
