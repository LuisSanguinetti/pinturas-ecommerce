using System.ComponentModel.DataAnnotations;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Order
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }

    // Stored as int, backed by this enum — see design/order-state-machine.md
    // and Backend.Domain.StateMachine.OrderStateMachine for valid transitions.
    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    // Monetary breakdown, all in the store currency:
    //   Subtotal   = sum of net (tax-exclusive) line prices
    //   Discount   = amount removed by the applied promotion (on the net subtotal)
    //   TaxTotal   = IVA + IMESI computed on the discounted net (see OrderService)
    //   Total      = (Subtotal - Discount) + TaxTotal
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal Total { get; set; }

    public DateTime PlacedAt { get; set; }

    // Fulfilment data captured at checkout. Nullable strings because legacy/test
    // orders may predate these fields; checkout enforces phone (and address when
    // DeliveryMethod is Delivery).
    public DeliveryMethod DeliveryMethod { get; set; } = DeliveryMethod.Pickup;
    [MaxLength(50)]
    public string? ContactPhone { get; set; }
    [MaxLength(500)]
    public string? ShippingAddress { get; set; }
    [MaxLength(100)]
    public string? ShippingCity { get; set; }
    [MaxLength(1000)]
    public string? Notes { get; set; }

    public Customer Customer { get; set; } = null!;
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }
    public Invoice? Invoice { get; set; }
}
