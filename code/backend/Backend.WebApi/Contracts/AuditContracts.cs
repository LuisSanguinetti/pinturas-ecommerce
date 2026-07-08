namespace Backend.WebApi.Contracts;

public record AuditLogResponse(
    Guid Id,
    DateTime Timestamp,
    Guid? ActorCustomerId,
    string? ActorEmail,
    string Method,
    string Path,
    int StatusCode,
    string? ActorIp,
    string? CorrelationId);
