using Backend.BusinessLogic.Common;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.BusinessLogic.Orders;

public interface IOrderService
{
    Task<Order> CheckoutAsync(Guid customerId, Guid cartId);
    Task<PagedResult<Order>> ListAllAsync(int page, int pageSize);
    Task<Order> ConfirmPaymentAsync(Guid orderId, bool approved);
    Task<Order> UpdateStatusAsync(Guid orderId, OrderStatus newStatus);
    Task<Order> GetByIdAsync(Guid orderId);
    Task<IReadOnlyList<Order>> ListByCustomerAsync(Guid customerId);
    Task<IReadOnlyList<OrderItem>> ListItemsAsync(Guid orderId);
}
