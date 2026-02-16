using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using O2C.Api.Helpers;
using O2C.Core.Dtos;
using O2C.Core.Dtos.Shipments;
using O2C.Core.Entities;
using O2C.Core.Enums;
using O2C.Core.Interfaces;
using O2C.Infrastructure.Data;

namespace O2C.Api.Controllers;

[ApiController]
[Route("api/admin/shipments")]
[Authorize(Roles = "Admin")]
public class AdminShipmentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuditService _audit;

    public AdminShipmentsController(AppDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var total = await _db.Shipments.CountAsync();

        var shipments = await _db.Shipments
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new ShipmentDto(
                s.Id, s.OrderId, s.TrackingNumber, s.Carrier,
                s.Status, s.ShippedAt, s.DeliveredAt, s.CreatedAt))
            .ToListAsync();

        return Ok(new { items = shipments, totalCount = total, page, pageSize });
    }

    [HttpGet("{shipmentId:guid}")]
    public async Task<IActionResult> Get(Guid shipmentId)
    {
        var shipment = await _db.Shipments
            .Include(s => s.Events.OrderBy(e => e.OccurredAt))
            .FirstOrDefaultAsync(s => s.Id == shipmentId);

        if (shipment == null)
            return NotFound(new ApiError("Shipment not found."));

        return Ok(new ShipmentDetailDto(
            shipment.Id, shipment.OrderId, shipment.TrackingNumber, shipment.Carrier,
            shipment.Status, shipment.ShipToAddress, shipment.ShipToCity,
            shipment.ShipToPostcode, shipment.ShipToCountry,
            shipment.ShippedAt, shipment.DeliveredAt,
            shipment.Events.Select(e => new ShipmentEventDto(
                e.Status, e.Description, e.Location, e.OccurredAt)).ToList()));
    }

    /// <summary>
    /// Reship — creates a new shipment for the same order.
    /// </summary>
    [HttpPost("{shipmentId:guid}/reship")]
    public async Task<IActionResult> Reship(Guid shipmentId, [FromBody] ReshipRequest req)
    {
        var correlationId = HttpContext.GetCorrelationId();
        var original = await _db.Shipments.Include(s => s.Order).FirstOrDefaultAsync(s => s.Id == shipmentId);

        if (original == null)
            return NotFound(new ApiError("Shipment not found."));

        var newShipment = new Shipment
        {
            Id = Guid.NewGuid(),
            OrderId = original.OrderId,
            TrackingNumber = $"RSHP-{Guid.NewGuid().ToString("N")[..8].ToUpper()}",
            Carrier = original.Carrier,
            Status = ShipmentStatus.Pending,
            ShipToAddress = original.ShipToAddress,
            ShipToCity = original.ShipToCity,
            ShipToPostcode = original.ShipToPostcode,
            ShipToCountry = original.ShipToCountry
        };

        _db.Shipments.Add(newShipment);
        await _db.SaveChangesAsync();

        await _audit.LogAsync("Shipment", newShipment.Id, "Reship",
            User.GetEmail(), reason: req.Reason, details: req.Notes,
            correlationId: correlationId, orderId: original.OrderId);

        return Ok(new ShipmentDto(newShipment.Id, newShipment.OrderId,
            newShipment.TrackingNumber, newShipment.Carrier,
            newShipment.Status, null, null, newShipment.CreatedAt));
    }

    /// <summary>
    /// Record a shipment exception (delay, address issue, etc.).
    /// </summary>
    [HttpPost("{shipmentId:guid}/exception")]
    public async Task<IActionResult> Exception(Guid shipmentId, [FromBody] ShipmentExceptionRequest req)
    {
        var correlationId = HttpContext.GetCorrelationId();
        var shipment = await _db.Shipments.FindAsync(shipmentId);

        if (shipment == null)
            return NotFound(new ApiError("Shipment not found."));

        shipment.Status = ShipmentStatus.Exception;
        shipment.UpdatedAt = DateTime.UtcNow;

        // add an event to the timeline
        _db.ShipmentEvents.Add(new ShipmentEvent
        {
            Id = Guid.NewGuid(),
            ShipmentId = shipmentId,
            Status = ShipmentStatus.Exception,
            Description = $"{req.ExceptionType}: {req.Reason}",
            OccurredAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();

        await _audit.LogAsync("Shipment", shipmentId, $"Exception:{req.ExceptionType}",
            User.GetEmail(), reason: req.Reason, details: req.Notes,
            correlationId: correlationId, orderId: shipment.OrderId);

        return Ok(new { shipmentId, status = shipment.Status.ToString() });
    }
}
