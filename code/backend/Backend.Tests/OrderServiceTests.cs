using Backend.BusinessLogic.Invoicing;
using Backend.BusinessLogic.Orders;
using Backend.BusinessLogic.Payments;
using Backend.BusinessLogic.Promotions;
using Backend.DataAccess.Context;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Tests;

public class OrderServiceTests
{
    private static OrderService CreateService(AppDbContext ctx)
    {
        var promotionService = new PromotionService(
            TestDbContextFactory.Repo<Promotion>(ctx),
            TestDbContextFactory.Repo<PromotionTarget>(ctx),
            TestDbContextFactory.Repo<Category>(ctx),
            new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        return new OrderService(
            TestDbContextFactory.Repo<Order>(ctx),
            TestDbContextFactory.Repo<OrderItem>(ctx),
            TestDbContextFactory.Repo<Cart>(ctx),
            TestDbContextFactory.Repo<CartItem>(ctx),
            TestDbContextFactory.Repo<Variant>(ctx),
            TestDbContextFactory.Repo<Product>(ctx),
            TestDbContextFactory.Repo<Inventory>(ctx),
            TestDbContextFactory.Repo<Payment>(ctx),
            promotionService,
            new PendingPaymentGatewayService(),
            new ManualInvoiceService(TestDbContextFactory.Repo<Invoice>(ctx)),
            new Backend.DataAccess.Repositories.UnitOfWork(ctx));
    }

    [Fact]
    public async Task Checkout_ComputesSubtotalAndTax_NoPromotion()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m, ivaRate: 0.22m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 2);

        var order = (await CreateService(ctx).CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;

        Assert.Equal(200m, order.Subtotal);
        Assert.Equal(0m, order.Discount);
        Assert.Equal(44m, order.TaxTotal);
        Assert.Equal(244m, order.Total);
        Assert.Equal(OrderStatus.PaymentPending, order.Status);
    }

    [Fact]
    public async Task Checkout_AppliesPercentagePromotion()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m, ivaRate: 0.22m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        ctx.Promotions.Add(new Promotion
        {
            Id = Guid.NewGuid(),
            Name = "10% off",
            DiscountType = DiscountType.Percentage,
            Value = 10m,
            StartsAt = DateTime.UtcNow.AddDays(-1),
            EndsAt = DateTime.UtcNow.AddDays(1),
        });
        await ctx.SaveChangesAsync();

        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 2);

        var order = (await CreateService(ctx).CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;

        Assert.Equal(200m, order.Subtotal);
        Assert.Equal(20m, order.Discount);
        Assert.Equal(39.60m, order.TaxTotal);
        Assert.Equal(219.60m, order.Total);
    }

    [Fact]
    public async Task Checkout_ExceedingStock_Throws_Overselling()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 1);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 5);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(ctx).CheckoutAsync(customerId, cart.Id, TestData.Pickup()));
    }

    [Fact]
    public async Task Checkout_ReservesStock()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 50m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 3);

        await CreateService(ctx).CheckoutAsync(customerId, cart.Id, TestData.Pickup());

        var inventory = ctx.Inventories.First(i => i.VariantId == variant.Id);
        Assert.Equal(3, inventory.QuantityReserved);
    }

    [Fact]
    public async Task Checkout_ComputesImesiIntoIvaBase()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        // net 100, IMESI 10% => 10, IVA 22% on (100+10)=110 => 24.20, tax = 34.20
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m, ivaRate: 0.22m, imesiRate: 0.10m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 1);

        var order = (await CreateService(ctx).CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;

        Assert.Equal(100m, order.Subtotal);
        Assert.Equal(34.20m, order.TaxTotal);
        Assert.Equal(134.20m, order.Total);
    }

    [Fact]
    public async Task Checkout_AppliesFixedPromotion()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m, ivaRate: 0.22m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        ctx.Promotions.Add(new Promotion
        {
            Id = Guid.NewGuid(),
            Name = "$30 off",
            DiscountType = DiscountType.Fixed,
            Value = 30m,
            StartsAt = DateTime.UtcNow.AddDays(-1),
            EndsAt = DateTime.UtcNow.AddDays(1),
        });
        await ctx.SaveChangesAsync();

        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 2);

        var order = (await CreateService(ctx).CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;

        // A fixed promotion is $30 off EACH unit: 2 units => 60 off, net 140, IVA 30.80.
        Assert.Equal(200m, order.Subtotal);
        Assert.Equal(60m, order.Discount);
        Assert.Equal(30.80m, order.TaxTotal);
        Assert.Equal(170.80m, order.Total);
    }

    [Fact]
    public async Task ConfirmPayment_Approved_MarksPaidAndEmitsInvoice()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 2);
        var service = CreateService(ctx);
        var order = (await service.CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;

        var confirmed = await service.ConfirmPaymentAsync(order.Id, approved: true);

        Assert.Equal(OrderStatus.Paid, confirmed.Status);
        Assert.Equal(PaymentStatus.Approved, ctx.Payments.First(p => p.OrderId == order.Id).Status);
        Assert.True(ctx.Invoices.Any(i => i.OrderId == order.Id));
    }

    [Fact]
    public async Task ConfirmPayment_Rejected_ReleasesStock()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 4);
        var service = CreateService(ctx);
        var order = (await service.CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;

        var confirmed = await service.ConfirmPaymentAsync(order.Id, approved: false);

        Assert.Equal(OrderStatus.PaymentFailed, confirmed.Status);
        Assert.Equal(0, ctx.Inventories.First(i => i.VariantId == variant.Id).QuantityReserved);
    }

    [Fact]
    public async Task UpdateStatus_Cancelled_ReleasesStock()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 4);
        var service = CreateService(ctx);
        var order = (await service.CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;

        await service.UpdateStatusAsync(order.Id, OrderStatus.Cancelled);

        Assert.Equal(0, ctx.Inventories.First(i => i.VariantId == variant.Id).QuantityReserved);
    }

    [Fact]
    public async Task ListAll_ReturnsOrdersNewestFirst_Paged()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m);
        var service = CreateService(ctx);

        for (var i = 0; i < 3; i++)
        {
            var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
            var customerId = Guid.NewGuid();
            var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 1);
            await service.CheckoutAsync(customerId, cart.Id, TestData.Pickup());
        }

        var page = await service.ListAllAsync(1, 2);

        Assert.Equal(3, page.Total);
        Assert.Equal(2, page.Items.Count);
        // Newest first.
        Assert.True(page.Items[0].PlacedAt >= page.Items[1].PlacedAt);
    }

    [Fact]
    public async Task UpdateStatus_Shipped_FulfillsStock()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 3);
        var service = CreateService(ctx);
        var order = (await service.CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;
        await service.ConfirmPaymentAsync(order.Id, approved: true);
        await service.UpdateStatusAsync(order.Id, OrderStatus.Processing);

        await service.UpdateStatusAsync(order.Id, OrderStatus.Shipped);

        var inventory = ctx.Inventories.First(i => i.VariantId == variant.Id);
        Assert.Equal(7, inventory.QuantityOnHand);   // 10 - 3 fulfilled
        Assert.Equal(0, inventory.QuantityReserved);
    }

    [Fact]
    public async Task Checkout_PartialStockFailure_ReleasesEarlierReservations()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m);
        var variantOk = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var variantShort = await TestData.AddVariantAsync(ctx, product.Id, stock: 1);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variantOk.Id, quantity: 2);
        ctx.CartItems.Add(new CartItem { Id = Guid.NewGuid(), CartId = cart.Id, VariantId = variantShort.Id, Quantity = 5 });
        await ctx.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(ctx).CheckoutAsync(customerId, cart.Id, TestData.Pickup()));

        // The successful first reservation must have been compensated.
        Assert.Equal(0, ctx.Inventories.First(i => i.VariantId == variantOk.Id).QuantityReserved);
        Assert.Equal(0, ctx.Inventories.First(i => i.VariantId == variantShort.Id).QuantityReserved);
    }

    [Fact]
    public async Task Checkout_StoresFulfilmentInfo()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 1);
        var info = new CheckoutInfo(DeliveryMethod.Delivery, "099 555 111", "Av. Italia 1234", "Montevideo", "Timbre roto");

        var order = (await CreateService(ctx).CheckoutAsync(customerId, cart.Id, info)).Order;

        Assert.Equal(DeliveryMethod.Delivery, order.DeliveryMethod);
        Assert.Equal("099 555 111", order.ContactPhone);
        Assert.Equal("Av. Italia 1234", order.ShippingAddress);
        Assert.Equal("Montevideo", order.ShippingCity);
        Assert.Equal("Timbre roto", order.Notes);
    }

    [Fact]
    public async Task Checkout_DeliveryWithoutAddress_Throws()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 1);
        var info = new CheckoutInfo(DeliveryMethod.Delivery, "099 555 111", null, null, null);

        await Assert.ThrowsAsync<ArgumentException>(
            () => CreateService(ctx).CheckoutAsync(customerId, cart.Id, info));
    }

    [Fact]
    public async Task CancelStalePaymentPending_CancelsAndReleasesStock()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 4);
        var service = CreateService(ctx);
        var order = (await service.CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;

        // Backdate the order so it counts as stale.
        var placed = ctx.Orders.First(o => o.Id == order.Id);
        placed.PlacedAt = DateTime.UtcNow.AddDays(-2);
        await ctx.SaveChangesAsync();

        var cancelled = await service.CancelStalePaymentPendingAsync(TimeSpan.FromHours(24));

        Assert.Equal(1, cancelled);
        Assert.Equal(OrderStatus.Cancelled, ctx.Orders.First(o => o.Id == order.Id).Status);
        Assert.Equal(0, ctx.Inventories.First(i => i.VariantId == variant.Id).QuantityReserved);
    }
}
