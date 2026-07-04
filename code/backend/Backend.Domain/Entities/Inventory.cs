namespace Backend.Domain.Entities;

public class Inventory
{
    public Guid Id { get; set; }
    public Guid VariantId { get; set; }
    public int QuantityOnHand { get; set; }
    public int QuantityReserved { get; set; }

    // Concurrency token is Postgres's built-in `xmin` system column, configured
    // via UseXminAsConcurrencyToken() in AppDbContext — no explicit property needed.
    // This guards against overselling under concurrent orders (CLAUDE.md obligation #5).

    public Variant Variant { get; set; } = null!;
}
