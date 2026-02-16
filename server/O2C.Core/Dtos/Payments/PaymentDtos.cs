using O2C.Core.Enums;

namespace O2C.Core.Dtos.Payments;

public record AuthorizePaymentRequest(
    Guid OrderId,
    decimal Amount,
    string Currency,
    string Method,
    string IdempotencyKey
);

public record CapturePaymentRequest(string IdempotencyKey);

public record PaymentResultDto(Guid PaymentId, PaymentStatus Status, string? FailureReason);

public record PaymentDetailDto(
    Guid Id,
    Guid OrderId,
    decimal Amount,
    string Currency,
    string Method,
    PaymentStatus Status,
    string? FailureReason,
    decimal RefundedAmount,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

// admin refund
public record RefundRequest(
    decimal Amount,
    string ReasonCode,
    string? Notes,
    string IdempotencyKey
);
