using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using O2C.Api.Helpers;
using O2C.Core.Dtos;
using O2C.Core.Dtos.Orders;
using O2C.Core.Enums;
using O2C.Core.Interfaces;
using O2C.Infrastructure.Data;

namespace O2C.Api.Controllers;

[ApiController]
[Route("api/admin/orders")]
[Authorize(Roles = "Admin")]
public class AdminOrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuditService _audit;

    public AdminOrdersController(AppDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    /// <summary>
    /// Admin search — looks up orders by order number, customer email, status, or date range.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] OrderHistoryQuery q)
    {
        var query = _db.Orders.AsQueryable();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim().ToLower();
            query = query.Where(o =>
                o.OrderNumber.ToLower().Contains(term) ||
                o.ContactEmail.ToLower().Contains(term));
        }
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
    /// Admin order detail — same Order 360 view as customer, but also accessible for any order.
    /// </summary>
    [HttpGet("{orderId:guid}")]
    public async Task<IActionResult> Get(Guid orderId)
    {
        var order = await _db.Orders
            .Include(o => o.Lines)
            .Include(o => o.Payments)
            .Include(o => o.Shipments)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null)
            return NotFound(new ApiError("Order not found."));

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

    /// <summary>
    /// Admin actions on an order — cancel, hold, release, or add notes.
    /// Every action requires a reason for the audit trail.
    /// </summary>
    [HttpPost("{orderId:guid}/action")]
    public async Task<IActionResult> Action(Guid orderId, [FromBody] AdminOrderActionRequest req)
    {
        var correlationId = HttpContext.GetCorrelationId();
        var order = await _db.Orders.FindAsync(orderId);

        if (order == null)
            return NotFound(new ApiError("Order not found."));

        if (string.IsNullOrWhiteSpace(req.Reason))
            return BadRequest(new ApiError("A reason is required for admin actions."));

        switch (req.Action.ToLower())
        {
            case "cancel":
                order.Status = OrderStatus.Cancelled;
                break;
            case "hold":
                order.Status = OrderStatus.OnHold;
                break;
            case "release":
                order.Status = OrderStatus.Processing;
                break;
            default:
                // just a note — no status change
                break;
        }

        order.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.LogAsync("Order", orderId, $"Admin:{req.Action}",
            User.GetEmail(), reason: req.Reason,
            details: req.Notes, correlationId: correlationId, orderId: orderId);

        return Ok(new { orderId, status = order.Status.ToString(), action = req.Action });
    }
}
