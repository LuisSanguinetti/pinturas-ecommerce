namespace Backend.Domain.Entities;

public class Variant
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public required string Sku { get; set; }
    public required string Color { get; set; }
    public decimal SizeLiters { get; set; }
    public decimal? PriceOverride { get; set; }

    public Product Product { get; set; } = null!;
    public Inventory? Inventory { get; set; }
}
