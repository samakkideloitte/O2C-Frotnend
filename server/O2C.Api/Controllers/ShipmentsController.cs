using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using O2C.Core.Dtos;
using O2C.Core.Dtos.Shipments;
using O2C.Infrastructure.Data;

namespace O2C.Api.Controllers;

[ApiController]
[Route("api/shipments")]
[Authorize]
public class ShipmentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ShipmentsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Get shipments for a specific order (used on the tracking page).
    /// </summary>
    [HttpGet("by-order/{orderId:guid}")]
    public async Task<IActionResult> GetByOrder(Guid orderId)
    {
        var shipments = await _db.Shipments
            .Where(s => s.OrderId == orderId)
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new ShipmentDto(
                s.Id, s.OrderId, s.TrackingNumber, s.Carrier,
                s.Status, s.ShippedAt, s.DeliveredAt, s.CreatedAt))
            .ToListAsync();

        return Ok(shipments);
    }

    /// <summary>
    /// Shipment detail with full event timeline. This powers the tracking view.
    /// </summary>
    [HttpGet("{shipmentId:guid}/events")]
    public async Task<IActionResult> GetEvents(Guid shipmentId)
    {
        var shipment = await _db.Shipments
            .Include(s => s.Events.OrderBy(e => e.OccurredAt))
            .FirstOrDefaultAsync(s => s.Id == shipmentId);

        if (shipment == null)
            return NotFound(new ApiError("Shipment not found."));

        var detail = new ShipmentDetailDto(
            shipment.Id, shipment.OrderId, shipment.TrackingNumber, shipment.Carrier,
            shipment.Status, shipment.ShipToAddress, shipment.ShipToCity,
            shipment.ShipToPostcode, shipment.ShipToCountry,
            shipment.ShippedAt, shipment.DeliveredAt,
            shipment.Events.Select(e => new ShipmentEventDto(
                e.Status, e.Description, e.Location, e.OccurredAt)).ToList()
        );

        return Ok(detail);
    }
}
