using O2C.Core.Enums;

namespace O2C.Core.Dtos.Orders;

// --- place order flow ---

public record PlaceOrderRequest(
    string ContactEmail,
    string ShippingName,
    string ShippingAddress,
    string ShippingCity,
    string ShippingPostcode,
    string ShippingCountry,
    string DeliveryOption,
    string? BillingAddress,
    string? BillingCity,
    string? BillingPostcode,
    string? BillingCountry,
    string? PromoCode,
    List<OrderLineRequest> Lines,
    string IdempotencyKey
);

public record OrderLineRequest(Guid ProductId, string Sku, int Quantity);

public record PlaceOrderResponse(Guid OrderId, string OrderNumber, string Status);

// --- order read models ---

public record OrderSummaryDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    decimal Total,
    DateTime CreatedAt
);

public record OrderDetailDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    string ContactEmail,
    string ShippingName,
    string ShippingAddress,
    string ShippingCity,
    string ShippingPostcode,
    string ShippingCountry,
    string DeliveryOption,
    string? PromoCode,
    decimal Subtotal,
    decimal ShippingCost,
    decimal Discount,
    decimal Total,
    DateTime CreatedAt,
    List<OrderLineDto> Lines,
    PaymentSnapshotDto? LatestPayment,
    ShipmentSnapshotDto? LatestShipment
);

public record OrderLineDto(
    string Sku,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal
);

public record PaymentSnapshotDto(Guid PaymentId, PaymentStatus Status, decimal Amount);
public record ShipmentSnapshotDto(Guid ShipmentId, ShipmentStatus Status, string? TrackingNumber);

// --- admin order actions ---

public record AdminOrderActionRequest(string Action, string Reason, string? Notes);

public record OrderHistoryQuery(
    string? Search,
    OrderStatus? Status,
    DateTime? FromDate,
    DateTime? ToDate,
    int Page = 1,
    int PageSize = 20
);
