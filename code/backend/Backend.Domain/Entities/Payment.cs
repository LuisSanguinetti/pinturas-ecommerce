using System.ComponentModel.DataAnnotations;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Payment
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }

    // "MercadoPago" | "dLocal" — hosted checkout only, never raw card data (PCI).
    [MaxLength(50)]
    public required string Provider { get; set; }
    [MaxLength(200)]
    public string? ProviderReference { get; set; }

    // Provider's hosted-checkout redirect URL (e.g. Checkout Pro init_point).
    [MaxLength(1000)]
    public string? CheckoutUrl { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public decimal Amount { get; set; }

    public Order Order { get; set; } = null!;
}
