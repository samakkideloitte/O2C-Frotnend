using O2C.Core.Enums;

namespace O2C.Core.Entities;

public class Payment
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Method { get; set; } = string.Empty;  // card, paypal, etc.
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string? FailureReason { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;

    // refund tracking
    public decimal RefundedAmount { get; set; }
    public string? RefundReason { get; set; }
    public string? RefundNotes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // nav
    public Order Order { get; set; } = null!;
}
