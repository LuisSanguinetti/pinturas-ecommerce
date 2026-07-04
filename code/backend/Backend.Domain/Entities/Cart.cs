namespace Backend.Domain.Entities;

public class Cart
{
    public Guid Id { get; set; }

    // Nullable — anonymous (session-only) carts are allowed.
    public Guid? CustomerId { get; set; }
    public Guid SessionToken { get; set; }

    public Customer? Customer { get; set; }
    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}
