namespace Backend.Domain.Entities;

public class Product
{
    public Guid Id { get; set; }

    // Join key to the MVD Factura item — set/updated only by the product importer.
    // See design/domain-model.md and the product importer notes in code/backend/README.md.
    public required string Code { get; set; }

    public required string Name { get; set; }
    public string? Description { get; set; }

    // Nullable: a freshly imported product carries only invoicing-grade fields and
    // isn't sectioned/categorized/branded until an admin authors that in the panel.
    // The importer never sets or overwrites these (see IProductImporter).
    public Guid? SectionId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? BrandId { get; set; }

    public decimal BasePrice { get; set; }
    public decimal IvaRate { get; set; }
    public decimal ImesiRate { get; set; }

    // Public URL of the primary product image in object storage (Cloudflare R2 / S3).
    // The file itself is never stored on the app server — see IImageStorageService.
    public string? ImageUrl { get; set; }

    public Section? Section { get; set; }
    public Category? Category { get; set; }
    public Brand? Brand { get; set; }
    public ICollection<Variant> Variants { get; set; } = new List<Variant>();
}
