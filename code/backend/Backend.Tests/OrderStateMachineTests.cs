using Backend.Domain.Enums;
using Backend.Domain.StateMachine;

namespace Backend.Tests;

public class OrderStateMachineTests
{
    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.PaymentPending, true)]
    [InlineData(OrderStatus.Pending, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.Pending, OrderStatus.Shipped, false)]
    [InlineData(OrderStatus.PaymentPending, OrderStatus.Paid, true)]
    [InlineData(OrderStatus.PaymentPending, OrderStatus.PaymentFailed, true)]
    [InlineData(OrderStatus.PaymentFailed, OrderStatus.PaymentPending, true)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Pending, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Pending, false)]
    public void CanTransition_MatchesStateDiagram(OrderStatus from, OrderStatus to, bool expected)
    {
        Assert.Equal(expected, OrderStateMachine.CanTransition(from, to));
    }

    [Fact]
    public void Transition_UpdatesOrderStatus_WhenValid()
    {
        var order = new Backend.Domain.Entities.Order
        {
            Id = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            Status = OrderStatus.Pending,
        };

        OrderStateMachine.Transition(order, OrderStatus.PaymentPending);

        Assert.Equal(OrderStatus.PaymentPending, order.Status);
    }

    [Fact]
    public void Transition_Throws_WhenInvalid()
    {
        var order = new Backend.Domain.Entities.Order
        {
            Id = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            Status = OrderStatus.Pending,
        };

        Assert.Throws<InvalidOperationException>(() => OrderStateMachine.Transition(order, OrderStatus.Delivered));
    }
}
