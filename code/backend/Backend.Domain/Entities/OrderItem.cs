namespace Backend.Domain.Entities;

public class OrderItem
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid VariantId { get; set; }
    public int Quantity { get; set; }

    // Original unit price at purchase (before any promotion).
    public decimal UnitPriceAtPurchase { get; set; }

    // Total promotion discount applied to this line (for the whole quantity).
    // Line paid = UnitPriceAtPurchase * Quantity - LineDiscount. Always >= 0.
    public decimal LineDiscount { get; set; }

    public Order Order { get; set; } = null!;
    public Variant Variant { get; set; } = null!;
}
