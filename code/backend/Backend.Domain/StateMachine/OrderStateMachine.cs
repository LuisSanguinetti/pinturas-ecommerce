using Backend.Domain.Enums;

namespace Backend.Domain.StateMachine;

// Integer-state + helper-mapping pattern carried over from prior work (DarkKitchen).
// See design/order-state-machine.md for the full transition diagram and invariants.
public static class OrderStateMachine
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> ValidTransitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.PaymentPending, OrderStatus.Cancelled],
        [OrderStatus.PaymentPending] = [OrderStatus.Paid, OrderStatus.PaymentFailed, OrderStatus.Cancelled],
        [OrderStatus.PaymentFailed] = [OrderStatus.PaymentPending],
        [OrderStatus.Paid] = [OrderStatus.Processing, OrderStatus.Refunded],
        [OrderStatus.Processing] = [OrderStatus.Shipped, OrderStatus.Cancelled],
        [OrderStatus.Shipped] = [OrderStatus.Delivered, OrderStatus.Refunded],
        [OrderStatus.Delivered] = [OrderStatus.Refunded],
        [OrderStatus.Cancelled] = [],
        [OrderStatus.Refunded] = [],
    };

    public static bool CanTransition(OrderStatus from, OrderStatus to)
        => ValidTransitions.TryGetValue(from, out var allowed) && allowed.Contains(to);

    public static void Transition(Backend.Domain.Entities.Order order, OrderStatus to)
    {
        if (!CanTransition(order.Status, to))
        {
            throw new InvalidOperationException($"Cannot transition order from {order.Status} to {to}.");
        }

        order.Status = to;
    }
}
