namespace O2C.Core.Entities;

/// <summary>
/// Cross-service audit trail — every meaningful action gets one of these.
/// Ties together via CorrelationId so you can trace an entire workflow.
/// </summary>
public class AuditEntry
{
    public Guid Id { get; set; }
    public string EntityType { get; set; } = string.Empty;   // "Order", "Payment", "Shipment"
    public Guid EntityId { get; set; }
    public string Action { get; set; } = string.Empty;        // "OrderPlaced", "PaymentCaptured", etc.
    public string? PerformedBy { get; set; }                   // user email or "system"
    public string? Reason { get; set; }                        // admin actions require a reason
    public string? Details { get; set; }                       // JSON blob of extra data
    public string? CorrelationId { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    // optional FK back to order for easy querying
    public Guid? OrderId { get; set; }
    public Order? Order { get; set; }
}
