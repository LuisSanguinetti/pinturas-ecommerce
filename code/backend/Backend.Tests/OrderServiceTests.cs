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
        var promotionService = new PromotionService(TestDbContextFactory.Repo<Promotion>(ctx));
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
            new ManualInvoiceService(TestDbContextFactory.Repo<Invoice>(ctx)));
    }

    [Fact]
    public async Task Checkout_ComputesSubtotalAndTax_NoPromotion()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 100m, ivaRate: 0.22m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 2);

        var order = await CreateService(ctx).CheckoutAsync(customerId, cart.Id);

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

        var order = await CreateService(ctx).CheckoutAsync(customerId, cart.Id);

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
            () => CreateService(ctx).CheckoutAsync(customerId, cart.Id));
    }

    [Fact]
    public async Task Checkout_ReservesStock()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 50m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 3);

        await CreateService(ctx).CheckoutAsync(customerId, cart.Id);

        var inventory = ctx.Inventories.First(i => i.VariantId == variant.Id);
        Assert.Equal(3, inventory.QuantityReserved);
    }
}
