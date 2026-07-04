namespace Backend.Domain.Entities;

// Backs the GUID token-based auth pattern carried over from prior work (DarkKitchen):
// a bearer token is just this row's Id, looked up on each request by the auth filter.
public class Session
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    public Customer Customer { get; set; } = null!;
}
