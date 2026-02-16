namespace O2C.Core.Dtos;

public record ApiError(string Message, string? CorrelationId = null, object? Errors = null);
