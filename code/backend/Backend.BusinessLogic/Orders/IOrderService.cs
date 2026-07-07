using Backend.BusinessLogic.Common;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.BusinessLogic.Orders;

// Fulfilment details captured at checkout. Phone is always required; address is
// required when DeliveryMethod is Delivery.
public record CheckoutInfo(
    DeliveryMethod DeliveryMethod,
    string ContactPhone,
    string? ShippingAddress,
    string? ShippingCity,
    string? Notes);

// PaymentUrl is the provider's hosted-checkout redirect for the shopper; null
// until a real payment gateway is configured.
public record CheckoutResult(Order Order, string? PaymentUrl);

public interface IOrderService
{
    Task<CheckoutResult> CheckoutAsync(Guid customerId, Guid cartId, CheckoutInfo info);
    Task<PagedResult<Order>> ListAllAsync(int page, int pageSize, OrderStatus? status = null);

    // Cancels orders stuck in PaymentPending longer than `olderThan`, releasing
    // their stock reservations. Run periodically so abandoned checkouts can't
    // lock inventory forever. Returns how many orders were cancelled.
    Task<int> CancelStalePaymentPendingAsync(TimeSpan olderThan);
    Task<Order> ConfirmPaymentAsync(Guid orderId, bool approved);
    Task<Order> UpdateStatusAsync(Guid orderId, OrderStatus newStatus);
    Task<Order> GetByIdAsync(Guid orderId);
    Task<IReadOnlyList<Order>> ListByCustomerAsync(Guid customerId);
    Task<IReadOnlyList<OrderItem>> ListItemsAsync(Guid orderId);
}
