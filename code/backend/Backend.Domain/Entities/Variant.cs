using System.ComponentModel.DataAnnotations;
namespace Backend.Domain.Entities;

public class Variant
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    [MaxLength(64)]
    public required string Sku { get; set; }
    [MaxLength(100)]
    public required string Color { get; set; }
    public decimal SizeLiters { get; set; }
    public decimal? PriceOverride { get; set; }

    public Product Product { get; set; } = null!;
    public Inventory? Inventory { get; set; }
}
