using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Order
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }

    // Stored as int, backed by this enum — see design/order-state-machine.md
    // and Backend.Domain.StateMachine.OrderStateMachine for valid transitions.
    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal Total { get; set; }
    public DateTime PlacedAt { get; set; }

    public Customer Customer { get; set; } = null!;
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }
    public Invoice? Invoice { get; set; }
}
