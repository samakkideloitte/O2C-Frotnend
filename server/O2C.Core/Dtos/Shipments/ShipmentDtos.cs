using O2C.Core.Enums;

namespace O2C.Core.Dtos.Shipments;

public record ShipmentDto(
    Guid Id,
    Guid OrderId,
    string TrackingNumber,
    string Carrier,
    ShipmentStatus Status,
    DateTime? ShippedAt,
    DateTime? DeliveredAt,
    DateTime CreatedAt
);

public record ShipmentEventDto(
    ShipmentStatus Status,
    string Description,
    string? Location,
    DateTime OccurredAt
);

public record ShipmentDetailDto(
    Guid Id,
    Guid OrderId,
    string TrackingNumber,
    string Carrier,
    ShipmentStatus Status,
    string ShipToAddress,
    string ShipToCity,
    string ShipToPostcode,
    string ShipToCountry,
    DateTime? ShippedAt,
    DateTime? DeliveredAt,
    List<ShipmentEventDto> Events
);

// admin actions
public record ReshipRequest(string Reason, string? Notes);
public record ShipmentExceptionRequest(string ExceptionType, string Reason, string? Notes);
