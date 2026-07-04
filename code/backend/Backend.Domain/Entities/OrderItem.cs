namespace Backend.Domain.Entities;

public class OrderItem
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid VariantId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPriceAtPurchase { get; set; }

    public Order Order { get; set; } = null!;
    public Variant Variant { get; set; } = null!;
}
