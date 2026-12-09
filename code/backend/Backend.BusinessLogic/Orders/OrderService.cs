using Backend.BusinessLogic.Carts;
using Backend.BusinessLogic.Common;
using Backend.BusinessLogic.Invoicing;
using Backend.BusinessLogic.Payments;
using Backend.BusinessLogic.Promotions;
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
    IPromotionService promotionService,
    IPaymentGatewayService paymentGateway,
    IInvoiceService invoiceService,
    IUnitOfWork unitOfWork) : IOrderService
{
    private const int MaxConcurrencyRetries = 5;
    private const int MaxPageSize = 100;

    // Net-price working set built during checkout, before tax/discount are applied.
    // Carries the product's classification so targeted promotions resolve per line.
    private sealed record PricedLine(
        Guid VariantId, Guid ProductId, Guid? SectionId, Guid? CategoryId, Guid? BrandId,
        int Quantity, decimal UnitPrice, decimal IvaRate, decimal ImesiRate);

    public async Task<CheckoutResult> CheckoutAsync(Guid customerId, Guid cartId, CheckoutInfo info)
    {
        if (string.IsNullOrWhiteSpace(info.ContactPhone))
        {
            throw new ArgumentException("A contact phone is required to place an order.");
        }

        if (info.DeliveryMethod == DeliveryMethod.Delivery && string.IsNullOrWhiteSpace(info.ShippingAddress))
        {
            throw new ArgumentException("A shipping address is required for delivery orders.");
        }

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

        // Everything below runs atomically: on relational providers the unit of work
        // wraps it in a DB transaction, and the explicit compensation in the catch
        // covers providers without transactions (and doubles as belt-and-braces).
        CheckoutResult? placed = null;
        await unitOfWork.ExecuteAsync(async () => placed = await PlaceOrderAsync(customerId, items, info));
        return placed!;
    }

    private async Task<CheckoutResult> PlaceOrderAsync(Guid customerId, IReadOnlyList<CartItem> items, CheckoutInfo info)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            Status = OrderStatus.Pending,
            PlacedAt = DateTime.UtcNow,
            DeliveryMethod = info.DeliveryMethod,
            ContactPhone = info.ContactPhone.Trim(),
            ShippingAddress = info.ShippingAddress?.Trim(),
            ShippingCity = info.ShippingCity?.Trim(),
            Notes = info.Notes?.Trim(),
        };

        var lines = new List<PricedLine>();
        // Reservations already committed, so they can be compensated if a later
        // line fails — otherwise a mid-loop failure would leak reserved stock.
        var reserved = new List<(Guid VariantId, int Quantity)>();

        try
        {
            foreach (var item in items)
            {
                // Never trust what is stored in the cart: a zero/negative/absurd quantity
                // would turn into a negative amount and a negative stock reservation.
                if (item.Quantity is <= 0 or > CartService.MaxQuantityPerLine)
                {
                    throw new InvalidOperationException(
                        "The cart contains an invalid quantity. Remove the item and add it again.");
                }

                var variant = await variants.GetByIdAsync(item.VariantId)
                    ?? throw new KeyNotFoundException($"Variant '{item.VariantId}' not found.");
                var product = await products.GetByIdAsync(variant.ProductId)
                    ?? throw new KeyNotFoundException($"Product '{variant.ProductId}' not found.");

                // Prices come from the catalog at this instant, never from the client. A
                // row with no price (e.g. a bad import) is not for sale — never free.
                var unitPrice = variant.PriceOverride ?? product.BasePrice;
                if (unitPrice <= 0m)
                {
                    throw new InvalidOperationException($"'{product.Name}' is not available for purchase.");
                }

                await ReserveStockAsync(item.VariantId, item.Quantity);
                reserved.Add((item.VariantId, item.Quantity));

                lines.Add(new PricedLine(
                    item.VariantId, product.Id, product.SectionId, product.CategoryId, product.BrandId,
                    item.Quantity, unitPrice, product.IvaRate, product.ImesiRate));
            }
        }
        catch
        {
            foreach (var (variantId, quantity) in reserved)
            {
                await ReleaseStockAsync(variantId, quantity);
            }

            throw;
        }

        // --- Pricing ---
        // Assumption (documented in code/backend/README.md): unit prices are NET
        // (tax-exclusive); IVA/IMESI are added on top. IMESI is part of the base for
        // IVA (Uruguay), so IVA is computed on (net + IMESI). This assumption depends
        // on how the importer's MVD Factura prices are expressed and may need revisiting.
        // Targeted promotions applied per line (best non-stackable + stackable), then
        // IVA/IMESI computed on each line's discounted net. See PromotionEvaluator.
        var promotions = await promotionService.BuildEvaluatorAsync();
        decimal subtotal = 0m;
        decimal discount = 0m;
        decimal taxTotal = 0m;
        foreach (var line in lines)
        {
            var lineGross = line.UnitPrice * line.Quantity;
            subtotal += lineGross;

            // Rounded per line so the order's Discount is exactly the sum of what each
            // item stores (and what a future CFE line reports).
            var lineDiscount = decimal.Round(
                promotions.LineDiscount(
                    line.SectionId, line.CategoryId, line.BrandId, line.ProductId, lineGross, line.Quantity),
                2);
            discount += lineDiscount;

            var lineNet = lineGross - lineDiscount;
            var lineImesi = lineNet * line.ImesiRate;
            var lineIva = (lineNet + lineImesi) * line.IvaRate;
            taxTotal += lineImesi + lineIva;

            await orderItems.AddAsync(new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                VariantId = line.VariantId,
                Quantity = line.Quantity,
                UnitPriceAtPurchase = line.UnitPrice,
                LineDiscount = lineDiscount,
            });
        }

        order.Subtotal = decimal.Round(subtotal, 2);
        order.Discount = decimal.Round(discount, 2);
        order.TaxTotal = decimal.Round(taxTotal, 2);
        order.Total = decimal.Round((subtotal - discount) + taxTotal, 2);

        // Last line of defense: whatever happened above, an order can never owe the
        // shopper money or discount more than it is worth.
        if (order.Total < 0m || order.Discount < 0m || order.Discount > order.Subtotal)
        {
            foreach (var (variantId, quantity) in reserved)
            {
                await ReleaseStockAsync(variantId, quantity);
            }

            throw new InvalidOperationException("The order total could not be calculated. Please try again.");
        }

        await orders.AddAsync(order);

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
            CheckoutUrl = initiation.CheckoutUrl,
            Status = PaymentStatus.Pending,
            Amount = order.Total,
        });
        await payments.SaveChangesAsync();

        return new CheckoutResult(order, initiation.CheckoutUrl);
    }

    public async Task<Order> ConfirmPaymentAsync(Guid orderId, bool approved, decimal? paidAmount = null)
    {
        // One transaction: the payment row, the invoice queue entry, the stock release
        // and the order status move together or not at all.
        Order? confirmed = null;
        await unitOfWork.ExecuteAsync(async () => confirmed = await ApplyPaymentResultAsync(orderId, approved, paidAmount));
        return confirmed!;
    }

    private async Task<Order> ApplyPaymentResultAsync(Guid orderId, bool approved, decimal? paidAmount)
    {
        var order = await GetByIdAsync(orderId);
        var payment = (await payments.FindAsync(p => p.OrderId == orderId)).FirstOrDefault();
        var items = await orderItems.FindAsync(oi => oi.OrderId == orderId);

        if (!OrderStateMachine.CanTransition(order.Status, approved ? OrderStatus.Paid : OrderStatus.PaymentFailed))
        {
            // Replayed / late notification: nothing may change (checked before any write).
            throw new InvalidOperationException(
                $"Cannot apply a payment result to an order in status {order.Status}.");
        }

        // When the provider reports what was actually charged, it must be exactly what
        // this order costs. A "paid" notification for a smaller amount pays for nothing.
        if (approved && paidAmount is decimal reported && reported != order.Total)
        {
            throw new PaymentAmountMismatchException(orderId, order.Total, reported);
        }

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
        // Payment outcomes carry side effects (payment row, invoice queue, stock release)
        // that live in ConfirmPaymentAsync — a plain status change must never skip them.
        if (newStatus is OrderStatus.Paid or OrderStatus.PaymentFailed)
        {
            return await ConfirmPaymentAsync(orderId, approved: newStatus == OrderStatus.Paid);
        }

        Order? updated = null;
        await unitOfWork.ExecuteAsync(async () => updated = await ApplyStatusAsync(orderId, newStatus));
        return updated!;
    }

    private async Task<Order> ApplyStatusAsync(Guid orderId, OrderStatus newStatus)
    {
        var order = await GetByIdAsync(orderId);
        var items = await orderItems.FindAsync(oi => oi.OrderId == orderId);
        var previousStatus = order.Status;

        OrderStateMachine.Transition(order, newStatus);

        if (newStatus == OrderStatus.PaymentPending && previousStatus == OrderStatus.PaymentFailed)
        {
            // Retrying a failed payment: the failure released the stock, so take it back
            // (and fail the retry if it has been sold meanwhile) before money can move.
            var retaken = new List<(Guid VariantId, int Quantity)>();
            try
            {
                foreach (var item in items)
                {
                    await ReserveStockAsync(item.VariantId, item.Quantity);
                    retaken.Add((item.VariantId, item.Quantity));
                }
            }
            catch
            {
                foreach (var (variantId, quantity) in retaken)
                {
                    await ReleaseStockAsync(variantId, quantity);
                }

                order.Status = previousStatus;
                throw;
            }

            var payment = (await payments.FindAsync(p => p.OrderId == orderId)).FirstOrDefault();
            if (payment is not null)
            {
                payment.Status = PaymentStatus.Pending;
                payments.Update(payment);
                await payments.SaveChangesAsync();
            }
        }
        else if (newStatus == OrderStatus.Cancelled)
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
        else if (newStatus == OrderStatus.Refunded)
        {
            // The actual money return is done MANUALLY in the payment provider (Mercado
            // Pago / dLocal) — there is no automated refund. We mark the payment row so our
            // records match.
            var payment = (await payments.FindAsync(p => p.OrderId == orderId)).FirstOrDefault();
            if (payment is not null)
            {
                payment.Status = PaymentStatus.Refunded;
                payments.Update(payment);
                await payments.SaveChangesAsync();
            }

            // Stock: if the order was refunded from Paid, the goods were only reserved and
            // never shipped, so release the reservation back to sellable — unambiguously
            // correct. Refunds AFTER shipment (Shipped/Delivered) are NOT auto-restocked:
            // the goods physically left, and whether a return is resalable is a manual call.
            if (previousStatus == OrderStatus.Paid)
            {
                foreach (var item in items)
                {
                    await ReleaseStockAsync(item.VariantId, item.Quantity);
                }
            }
        }

        orders.Update(order);
        await orders.SaveChangesAsync();
        return order;
    }

    public async Task<int> CancelStalePaymentPendingAsync(TimeSpan olderThan)
    {
        var cutoff = DateTime.UtcNow - olderThan;
        var stale = await orders.FindAsync(o => o.Status == OrderStatus.PaymentPending && o.PlacedAt < cutoff);

        foreach (var order in stale)
        {
            var items = await orderItems.FindAsync(oi => oi.OrderId == order.Id);

            OrderStateMachine.Transition(order, OrderStatus.Cancelled);
            foreach (var item in items)
            {
                await ReleaseStockAsync(item.VariantId, item.Quantity);
            }

            // Keep the payment record consistent with the cancelled order.
            var payment = (await payments.FindAsync(p => p.OrderId == order.Id)).FirstOrDefault();
            if (payment is not null && payment.Status == PaymentStatus.Pending)
            {
                payment.Status = PaymentStatus.Rejected;
                payments.Update(payment);
            }

            orders.Update(order);
        }

        if (stale.Count > 0)
        {
            await orders.SaveChangesAsync();
        }

        return stale.Count;
    }

    public async Task<PagedResult<Order>> ListAllAsync(int page, int pageSize, OrderStatus? status = null)
    {
        page = page < 1 ? 1 : page;
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var (items, total) = await orders.GetPagedAsync<DateTime>(
            predicate: status == null ? null : o => o.Status == status,
            orderBy: o => o.PlacedAt,
            page,
            pageSize,
            descending: true);

        return new PagedResult<Order>(items, page, pageSize, total);
    }

    public async Task<Order> GetByIdAsync(Guid orderId)
        => await orders.GetByIdAsync(orderId) ?? throw new KeyNotFoundException($"Order '{orderId}' not found.");

    public Task<IReadOnlyList<Order>> ListByCustomerAsync(Guid customerId)
        => orders.FindAsync(o => o.CustomerId == customerId);

    public Task<IReadOnlyList<OrderItem>> ListItemsAsync(Guid orderId)
        => orderItems.FindAsync(oi => oi.OrderId == orderId);

    private async Task ReserveStockAsync(Guid variantId, int quantity)
    {
        if (quantity <= 0)
        {
            throw new InvalidOperationException("Cannot reserve a non-positive quantity.");
        }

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
