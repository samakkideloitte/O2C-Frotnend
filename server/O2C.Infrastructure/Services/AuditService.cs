using O2C.Core.Entities;
using O2C.Core.Interfaces;
using O2C.Infrastructure.Data;

namespace O2C.Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly AppDbContext _db;

    public AuditService(AppDbContext db)
    {
        _db = db;
    }

    public async Task LogAsync(string entityType, Guid entityId, string action,
        string? performedBy = null, string? reason = null,
        string? details = null, string? correlationId = null, Guid? orderId = null)
    {
        var entry = new AuditEntry
        {
            Id = Guid.NewGuid(),
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            PerformedBy = performedBy,
            Reason = reason,
            Details = details,
            CorrelationId = correlationId,
            OccurredAt = DateTime.UtcNow,
            OrderId = orderId
        };

        _db.AuditEntries.Add(entry);
        await _db.SaveChangesAsync();
    }
}
