using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using O2C.Core.Dtos.Admin;
using O2C.Core.Enums;
using O2C.Infrastructure.Data;

namespace O2C.Api.Controllers;

[ApiController]
[Route("api/admin/dashboard")]
[Authorize(Roles = "Admin")]
public class AdminDashboardController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminDashboardController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Work queues and trend tiles — one call to power the whole admin home page.
    /// All queries use the read model (no commands here).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var now = DateTime.UtcNow;
        var oneHourAgo = now.AddHours(-1);
        var oneDayAgo = now.AddDays(-1);
        var staleThreshold = now.AddHours(-4); // orders older than 4h in "accepted" are stale

        var paymentFailures = await _db.Payments.CountAsync(p => p.Status == PaymentStatus.Failed);
        var pendingTooLong = await _db.Orders.CountAsync(o =>
            o.Status == OrderStatus.Accepted && o.CreatedAt < staleThreshold);
        var shipmentsStuck = await _db.Shipments.CountAsync(s =>
            s.Status == ShipmentStatus.Exception);
        var ordersLastHour = await _db.Orders.CountAsync(o => o.CreatedAt >= oneHourAgo);
        var ordersLastDay = await _db.Orders.CountAsync(o => o.CreatedAt >= oneDayAgo);
        var revenueLastDay = await _db.Orders
            .Where(o => o.CreatedAt >= oneDayAgo && o.Status != OrderStatus.Cancelled)
            .SumAsync(o => o.Total);

        return Ok(new DashboardDto(
            paymentFailures, pendingTooLong, shipmentsStuck,
            ordersLastHour, ordersLastDay, revenueLastDay));
    }
}
