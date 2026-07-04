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

    public Customer Customer { get; set; } = null!;
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }
    public Invoice? Invoice { get; set; }
}
