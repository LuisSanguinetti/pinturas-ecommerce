using Backend.BusinessLogic.Invoicing;
using Backend.BusinessLogic.Payments;
using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Domain.StateMachine;
using Microsoft.EntityFrameworkCore;

namespace Backend.BusinessLogic.Orders;

public class OrderService(
    IRepository<Order> orders,
    IRepository<OrderItem> orderItems,
    IRepository<Cart> carts,
    IRepository<CartItem> cartItems,
    IRepository<Variant> variants,
    IRepository<Product> products,
    IRepository<Inventory> inventories,
    IRepository<Payment> payments,
    IPaymentGatewayService paymentGateway,
    IInvoiceService invoiceService) : IOrderService
{
    private const int MaxConcurrencyRetries = 5;

    public async Task<Order> CheckoutAsync(Guid customerId, Guid cartId)
    {
        var cart = await carts.GetByIdAsync(cartId) ?? throw new KeyNotFoundException($"Cart '{cartId}' not found.");
        if (cart.CustomerId != customerId)
        {
            throw new UnauthorizedAccessException("Cart does not belong to this customer.");
        }

        var items = await cartItems.FindAsync(ci => ci.CartId == cartId);
        if (items.Count == 0)
        {
            throw new InvalidOperationException("Cannot check out an empty cart.");
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            Status = OrderStatus.Pending,
            PlacedAt = DateTime.UtcNow,
        };

        decimal total = 0;
        var newOrderItems = new List<OrderItem>();

        foreach (var item in items)
        {
            var variant = await variants.GetByIdAsync(item.VariantId)
                ?? throw new KeyNotFoundException($"Variant '{item.VariantId}' not found.");

            await ReserveStockAsync(item.VariantId, item.Quantity);

            var product = await products.GetByIdAsync(variant.ProductId)
                ?? throw new KeyNotFoundException($"Product '{variant.ProductId}' not found.");
            var unitPrice = variant.PriceOverride ?? product.BasePrice;
            total += unitPrice * item.Quantity;

            newOrderItems.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                VariantId = item.VariantId,
                Quantity = item.Quantity,
                UnitPriceAtPurchase = unitPrice,
            });
        }

        order.Total = total;
        await orders.AddAsync(order);
        foreach (var orderItem in newOrderItems)
        {
            await orderItems.AddAsync(orderItem);
        }

        foreach (var item in items)
        {
            cartItems.Remove(item);
        }

        await orders.SaveChangesAsync();

        OrderStateMachine.Transition(order, OrderStatus.PaymentPending);
        orders.Update(order);
        await orders.SaveChangesAsync();

        var initiation = await paymentGateway.InitiatePaymentAsync(order);
        await payments.AddAsync(new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Provider = initiation.Provider,
            ProviderReference = initiation.ProviderReference,
            Status = PaymentStatus.Pending,
            Amount = order.Total,
        });
        await payments.SaveChangesAsync();

        return order;
    }

    public async Task<Order> ConfirmPaymentAsync(Guid orderId, bool approved)
    {
        var order = await GetByIdAsync(orderId);
        var payment = (await payments.FindAsync(p => p.OrderId == orderId)).FirstOrDefault();
        var items = await orderItems.FindAsync(oi => oi.OrderId == orderId);

        if (approved)
        {
            OrderStateMachine.Transition(order, OrderStatus.Paid);
            if (payment is not null)
            {
                payment.Status = PaymentStatus.Approved;
                payments.Update(payment);
                await payments.SaveChangesAsync();
            }

            await invoiceService.EmitAsync(order);
        }
        else
        {
            OrderStateMachine.Transition(order, OrderStatus.PaymentFailed);
            if (payment is not null)
            {
                payment.Status = PaymentStatus.Rejected;
                payments.Update(payment);
                await payments.SaveChangesAsync();
            }

            foreach (var item in items)
            {
                await ReleaseStockAsync(item.VariantId, item.Quantity);
            }
        }

        orders.Update(order);
        await orders.SaveChangesAsync();
        return order;
    }

    public async Task<Order> UpdateStatusAsync(Guid orderId, OrderStatus newStatus)
    {
        var order = await GetByIdAsync(orderId);
        var items = await orderItems.FindAsync(oi => oi.OrderId == orderId);

        OrderStateMachine.Transition(order, newStatus);

        if (newStatus == OrderStatus.Cancelled)
        {
            foreach (var item in items)
            {
                await ReleaseStockAsync(item.VariantId, item.Quantity);
            }
        }
        else if (newStatus == OrderStatus.Shipped)
        {
            foreach (var item in items)
            {
                await FulfillStockAsync(item.VariantId, item.Quantity);
            }
        }

        orders.Update(order);
        await orders.SaveChangesAsync();
        return order;
    }

    public async Task<Order> GetByIdAsync(Guid orderId)
        => await orders.GetByIdAsync(orderId) ?? throw new KeyNotFoundException($"Order '{orderId}' not found.");

    public Task<IReadOnlyList<Order>> ListByCustomerAsync(Guid customerId)
        => orders.FindAsync(o => o.CustomerId == customerId);

    public Task<IReadOnlyList<OrderItem>> ListItemsAsync(Guid orderId)
        => orderItems.FindAsync(oi => oi.OrderId == orderId);

    private async Task ReserveStockAsync(Guid variantId, int quantity)
    {
        var inventory = (await inventories.FindAsync(i => i.VariantId == variantId)).FirstOrDefault()
            ?? throw new KeyNotFoundException($"Inventory for variant '{variantId}' not found.");

        for (var attempt = 0; attempt < MaxConcurrencyRetries; attempt++)
        {
            var available = inventory.QuantityOnHand - inventory.QuantityReserved;
            if (available < quantity)
            {
                throw new InvalidOperationException($"Insufficient stock for variant '{variantId}'.");
            }

            inventory.QuantityReserved += quantity;
            inventories.Update(inventory);

            try
            {
                await inventories.SaveChangesAsync();
                return;
            }
            catch (DbUpdateConcurrencyException)
            {
                await inventories.ReloadAsync(inventory);
            }
        }

        throw new InvalidOperationException($"Could not reserve stock for variant '{variantId}' due to concurrent updates.");
    }

    private async Task ReleaseStockAsync(Guid variantId, int quantity)
    {
        var inventory = (await inventories.FindAsync(i => i.VariantId == variantId)).FirstOrDefault();
        if (inventory is null)
        {
            return;
        }

        for (var attempt = 0; attempt < MaxConcurrencyRetries; attempt++)
        {
            inventory.QuantityReserved = Math.Max(0, inventory.QuantityReserved - quantity);
            inventories.Update(inventory);

            try
            {
                await inventories.SaveChangesAsync();
                return;
            }
            catch (DbUpdateConcurrencyException)
            {
                await inventories.ReloadAsync(inventory);
            }
        }
    }

    private async Task FulfillStockAsync(Guid variantId, int quantity)
    {
        var inventory = (await inventories.FindAsync(i => i.VariantId == variantId)).FirstOrDefault();
        if (inventory is null)
        {
            return;
        }

        for (var attempt = 0; attempt < MaxConcurrencyRetries; attempt++)
        {
            inventory.QuantityReserved = Math.Max(0, inventory.QuantityReserved - quantity);
            inventory.QuantityOnHand = Math.Max(0, inventory.QuantityOnHand - quantity);
            inventories.Update(inventory);

            try
            {
                await inventories.SaveChangesAsync();
                return;
            }
            catch (DbUpdateConcurrencyException)
            {
                await inventories.ReloadAsync(inventory);
            }
        }
    }
}
