using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using O2C.Api.Helpers;
using O2C.Core.Dtos;
using O2C.Core.Dtos.Orders;
using O2C.Core.Entities;
using O2C.Core.Enums;
using O2C.Core.Interfaces;
using O2C.Infrastructure.Data;

namespace O2C.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuditService _audit;

    public OrdersController(AppDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    /// <summary>
    /// Place a new order. Uses an idempotency key so a browser refresh or retry
    /// won't create a duplicate — if the key was already used we return the existing order.
    /// </summary>
    [HttpPost("place")]
    public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequest req)
    {
        var customerId = User.GetUserId();
        var correlationId = HttpContext.GetCorrelationId();

        // idempotency check
        var existing = await _db.Orders
            .FirstOrDefaultAsync(o => o.IdempotencyKey == req.IdempotencyKey);
        if (existing != null)
            return Ok(new PlaceOrderResponse(existing.Id, existing.OrderNumber, existing.Status.ToString()));

        // validate stock availability
        var productIds = req.Lines.Select(l => l.ProductId).ToList();
        var products = await _db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        foreach (var line in req.Lines)
        {
            if (!products.ContainsKey(line.ProductId))
                return BadRequest(new ApiError($"Product {line.Sku} not found."));

            var product = products[line.ProductId];
            if (product.StockQty < line.Quantity)
                return BadRequest(new ApiError($"Insufficient stock for {product.Name}. Available: {product.StockQty}"));
        }

        // build the order
        var orderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";

        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = orderNumber,
            CustomerId = customerId,
            ContactEmail = req.ContactEmail,
            ShippingName = req.ShippingName,
            ShippingAddress = req.ShippingAddress,
            ShippingCity = req.ShippingCity,
            ShippingPostcode = req.ShippingPostcode,
            ShippingCountry = req.ShippingCountry,
            DeliveryOption = req.DeliveryOption,
            BillingAddress = req.BillingAddress,
            BillingCity = req.BillingCity,
            BillingPostcode = req.BillingPostcode,
            BillingCountry = req.BillingCountry,
            PromoCode = req.PromoCode,
            IdempotencyKey = req.IdempotencyKey,
            Status = OrderStatus.Accepted
        };

        decimal subtotal = 0;
        foreach (var line in req.Lines)
        {
            var product = products[line.ProductId];
            var lineTotal = product.Price * line.Quantity;
            subtotal += lineTotal;

            order.Lines.Add(new OrderLine
            {
                Id = Guid.NewGuid(),
                ProductId = line.ProductId,
                Sku = product.Sku,
                ProductName = product.Name,
                Quantity = line.Quantity,
                UnitPrice = product.Price,
                LineTotal = lineTotal
            });

            // decrement stock
            product.StockQty -= line.Quantity;
        }

        // simple shipping calc
        var shippingCost = req.DeliveryOption == "express" ? 14.99m : 4.99m;
        order.Subtotal = subtotal;
        order.ShippingCost = shippingCost;
        order.Total = subtotal + shippingCost - order.Discount;

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("Order", order.Id, "OrderPlaced",
            User.GetEmail(), details: $"Total: {order.Total:C}", correlationId: correlationId, orderId: order.Id);

        return Ok(new PlaceOrderResponse(order.Id, order.OrderNumber, order.Status.ToString()));
    }

    /// <summary>
    /// Order history for the logged-in customer. Paged, filterable by status and date.
    /// </summary>
    [HttpGet("history")]
    public async Task<IActionResult> History([FromQuery] OrderHistoryQuery q)
    {
        var customerId = User.GetUserId();

        var query = _db.Orders
            .Where(o => o.CustomerId == customerId)
            .AsQueryable();

        if (q.Status.HasValue)
            query = query.Where(o => o.Status == q.Status.Value);
        if (q.FromDate.HasValue)
            query = query.Where(o => o.CreatedAt >= q.FromDate.Value);
        if (q.ToDate.HasValue)
            query = query.Where(o => o.CreatedAt <= q.ToDate.Value);

        var total = await query.CountAsync();

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(o => new OrderSummaryDto(o.Id, o.OrderNumber, o.Status, o.Total, o.CreatedAt))
            .ToListAsync();

        return Ok(new { items = orders, totalCount = total, page = q.Page, pageSize = q.PageSize });
    }

    /// <summary>
    /// Full order detail with "Order 360" — order + latest payment + latest shipment in one call.
    /// </summary>
    [HttpGet("{orderId:guid}")]
    public async Task<IActionResult> GetOrder(Guid orderId)
    {
        var customerId = User.GetUserId();
        var isAdmin = User.IsInRole("Admin");

        var order = await _db.Orders
            .Include(o => o.Lines)
            .Include(o => o.Payments)
            .Include(o => o.Shipments)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null)
            return NotFound(new ApiError("Order not found."));

        // customers can only see their own orders
        if (!isAdmin && order.CustomerId != customerId)
            return Forbid();

        var latestPayment = order.Payments.OrderByDescending(p => p.CreatedAt).FirstOrDefault();
        var latestShipment = order.Shipments.OrderByDescending(s => s.CreatedAt).FirstOrDefault();

        var dto = new OrderDetailDto(
            order.Id, order.OrderNumber, order.Status,
            order.ContactEmail, order.ShippingName, order.ShippingAddress,
            order.ShippingCity, order.ShippingPostcode, order.ShippingCountry,
            order.DeliveryOption, order.PromoCode,
            order.Subtotal, order.ShippingCost, order.Discount, order.Total,
            order.CreatedAt,
            order.Lines.Select(l => new OrderLineDto(l.Sku, l.ProductName, l.Quantity, l.UnitPrice, l.LineTotal)).ToList(),
            latestPayment != null ? new PaymentSnapshotDto(latestPayment.Id, latestPayment.Status, latestPayment.Amount) : null,
            latestShipment != null ? new ShipmentSnapshotDto(latestShipment.Id, latestShipment.Status, latestShipment.TrackingNumber) : null
        );

        return Ok(dto);
    }
}
