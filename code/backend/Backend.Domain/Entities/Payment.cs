using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Payment
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }

    // "MercadoPago" | "dLocal" — hosted checkout only, never raw card data (CLAUDE.md obligation #2).
    public required string Provider { get; set; }
    public string? ProviderReference { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public decimal Amount { get; set; }

    public Order Order { get; set; } = null!;
}
