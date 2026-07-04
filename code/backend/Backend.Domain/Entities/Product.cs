namespace Backend.Domain.Entities;

public class Product
{
    public Guid Id { get; set; }

    // Join key to the MVD Factura item — set/updated only by the product importer.
    // See design/domain-model.md and CLAUDE.md "Product importer".
    public required string Code { get; set; }

    public required string Name { get; set; }
    public string? Description { get; set; }

    public Guid CategoryId { get; set; }
    public Guid BrandId { get; set; }

    public decimal BasePrice { get; set; }
    public decimal IvaRate { get; set; }
    public decimal ImesiRate { get; set; }

    public Category Category { get; set; } = null!;
    public Brand Brand { get; set; } = null!;
    public ICollection<Variant> Variants { get; set; } = new List<Variant>();
}
