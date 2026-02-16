namespace O2C.Core.Dtos.Admin;

public record DashboardDto(
    int PaymentFailures,
    int OrdersPendingTooLong,
    int ShipmentsStuck,
    int OrdersLastHour,
    int OrdersLastDay,
    decimal RevenueLastDay
);

public record AuditEntryDto(
    Guid Id,
    string EntityType,
    Guid EntityId,
    string Action,
    string? PerformedBy,
    string? Reason,
    string? Details,
    string? CorrelationId,
    DateTime OccurredAt
);

public record AuditQuery(
    string? CorrelationId,
    string? EntityType,
    Guid? EntityId,
    DateTime? From,
    DateTime? To,
    int Page = 1,
    int PageSize = 50
);
