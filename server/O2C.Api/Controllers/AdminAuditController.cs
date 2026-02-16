using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using O2C.Core.Dtos.Admin;
using O2C.Infrastructure.Data;

namespace O2C.Api.Controllers;

[ApiController]
[Route("api/admin/audit")]
[Authorize(Roles = "Admin")]
public class AdminAuditController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminAuditController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Unified audit timeline — "who did what when" across orders, payments, and shipments.
    /// Filter by correlation ID to trace a single workflow end-to-end.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Query([FromQuery] AuditQuery q)
    {
        var query = _db.AuditEntries.AsQueryable();

        if (!string.IsNullOrWhiteSpace(q.CorrelationId))
            query = query.Where(a => a.CorrelationId == q.CorrelationId);
        if (!string.IsNullOrWhiteSpace(q.EntityType))
            query = query.Where(a => a.EntityType == q.EntityType);
        if (q.EntityId.HasValue)
            query = query.Where(a => a.EntityId == q.EntityId.Value);
        if (q.From.HasValue)
            query = query.Where(a => a.OccurredAt >= q.From.Value);
        if (q.To.HasValue)
            query = query.Where(a => a.OccurredAt <= q.To.Value);

        var total = await query.CountAsync();

        var entries = await query
            .OrderByDescending(a => a.OccurredAt)
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(a => new AuditEntryDto(
                a.Id, a.EntityType, a.EntityId, a.Action,
                a.PerformedBy, a.Reason, a.Details,
                a.CorrelationId, a.OccurredAt))
            .ToListAsync();

        return Ok(new { items = entries, totalCount = total, page = q.Page, pageSize = q.PageSize });
    }

    /// <summary>
    /// Get all audit entries for a specific entity (e.g., /admin/audit/Order/{orderId}).
    /// </summary>
    [HttpGet("{entityType}/{entityId:guid}")]
    public async Task<IActionResult> ByEntity(string entityType, Guid entityId)
    {
        var entries = await _db.AuditEntries
            .Where(a => a.EntityType == entityType && a.EntityId == entityId)
            .OrderByDescending(a => a.OccurredAt)
            .Select(a => new AuditEntryDto(
                a.Id, a.EntityType, a.EntityId, a.Action,
                a.PerformedBy, a.Reason, a.Details,
                a.CorrelationId, a.OccurredAt))
            .ToListAsync();

        return Ok(entries);
    }
}
