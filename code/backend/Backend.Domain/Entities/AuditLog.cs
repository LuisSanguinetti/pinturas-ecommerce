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
}
