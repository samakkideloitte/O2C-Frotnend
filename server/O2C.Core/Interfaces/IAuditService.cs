namespace O2C.Core.Interfaces;

public interface IAuditService
{
    Task LogAsync(string entityType, Guid entityId, string action,
        string? performedBy = null, string? reason = null,
        string? details = null, string? correlationId = null, Guid? orderId = null);
}
