using System.ComponentModel.DataAnnotations;
namespace Backend.Domain.Entities;

// An immutable record of an admin write action, for accountability ("who did what").
// Populated automatically for admin-authenticated mutating requests — never stores
// request bodies, tokens or passwords, only the action metadata.
public class AuditLog
{
    public Guid Id { get; set; }
    public DateTime Timestamp { get; set; }

    // The admin who performed the action.
    public Guid? ActorCustomerId { get; set; }
    [MaxLength(320)]
    public string? ActorEmail { get; set; }

    [MaxLength(16)]
    public required string Method { get; set; }
    [MaxLength(500)]
    public required string Path { get; set; }
    public int StatusCode { get; set; }

    // Client IP (honouring the forwarded-headers config) and a per-request correlation
    // id, so an audited action can be tied back to the request logs.
    [MaxLength(64)]
    public string? ActorIp { get; set; }
    [MaxLength(128)]
    public string? CorrelationId { get; set; }
}
