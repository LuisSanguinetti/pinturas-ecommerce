using Backend.BusinessLogic.Carts;
using Backend.BusinessLogic.Invoicing;
using Backend.BusinessLogic.Orders;
using Backend.BusinessLogic.Payments;
using Backend.BusinessLogic.Promotions;
using Backend.DataAccess.Context;
using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace Backend.Tests;

// Money-path abuse cases: everything a shopper (or a sloppy admin action) could try
// in order to pay less than the catalog price, or to corrupt stock while doing so.
public class PricingIntegrityTests
{
    private static PromotionService Promotions(AppDbContext ctx) => new(
        TestDbContextFactory.Repo<Promotion>(ctx),
        TestDbContextFactory.Repo<PromotionTarget>(ctx),
        TestDbContextFactory.Repo<Category>(ctx),
        new ConfigurationBuilder().Build());

    private static CartService Carts(AppDbContext ctx) => new(
        TestDbContextFactory.Repo<Cart>(ctx),
        TestDbContextFactory.Repo<CartItem>(ctx),
        TestDbContextFactory.Repo<Variant>(ctx),
        TestDbContextFactory.Repo<Product>(ctx),
        TestDbContextFactory.Repo<Inventory>(ctx),
        new UnitOfWork(ctx),
        Promotions(ctx));

    private static OrderService Orders(AppDbContext ctx) => new(
        TestDbContextFactory.Repo<Order>(ctx),
        TestDbContextFactory.Repo<OrderItem>(ctx),
        TestDbContextFactory.Repo<Cart>(ctx),
        TestDbContextFactory.Repo<CartItem>(ctx),
        TestDbContextFactory.Repo<Variant>(ctx),
        TestDbContextFactory.Repo<Product>(ctx),
        TestDbContextFactory.Repo<Inventory>(ctx),
        TestDbContextFactory.Repo<Payment>(ctx),
        Promotions(ctx),
        new PendingPaymentGatewayService(),
        new ManualInvoiceService(TestDbContextFactory.Repo<Invoice>(ctx)),
        new UnitOfWork(ctx));

    // --- Quantity tampering ---

    // 5 + int.MaxValue wraps to a negative int. A negative line passes the stock check
    // ("requested > available" is false) and becomes a negative amount at checkout.
    [Fact]
    public async Task AddItem_QuantityThatOverflows_IsRejected()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 50);
        var cart = await TestData.AddCartWithItemAsync(ctx, Guid.NewGuid(), variant.Id, quantity: 5);

        await Assert.ThrowsAsync<ArgumentException>(
            () => Carts(ctx).AddItemAsync(cart.Id, variant.Id, int.MaxValue));

        Assert.Equal(5, ctx.CartItems.Single().Quantity);
    }

    [Fact]
    public async Task UpdateItem_AbsurdQuantity_IsRejected()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 50);
        var cart = await TestData.AddCartWithItemAsync(ctx, Guid.NewGuid(), variant.Id, quantity: 1);
        var itemId = ctx.CartItems.Single().Id;

        await Assert.ThrowsAsync<ArgumentException>(
            () => Carts(ctx).UpdateItemQuantityAsync(cart.Id, itemId, CartService.MaxQuantityPerLine + 1));
    }

    // Defense in depth: even if a bad quantity reached the cart table some other way,
    // checkout must refuse it instead of producing a negative total / negative reservation.
    [Fact]
    public async Task Checkout_NegativeQuantityLine_IsRejected_AndStockUntouched()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: -3);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Orders(ctx).CheckoutAsync(customerId, cart.Id, TestData.Pickup()));

        Assert.Empty(ctx.Orders);
        Assert.Equal(0, ctx.Inventories.Single().QuantityReserved);
    }

    // --- Price tampering ---

    // An unpriced catalog row (e.g. a dirty import) must not be buyable for free.
    [Fact]
    public async Task Checkout_ProductWithoutPrice_IsRejected()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 0m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 1);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Orders(ctx).CheckoutAsync(customerId, cart.Id, TestData.Pickup()));

        Assert.Empty(ctx.Orders);
        Assert.Equal(0, ctx.Inventories.Single().QuantityReserved);
    }

    [Fact]
    public async Task AddItem_ProductWithoutPrice_IsRejected()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, basePrice: 0m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var cart = new Cart { Id = Guid.NewGuid(), CustomerId = Guid.NewGuid(), SessionToken = Guid.NewGuid() };
        ctx.Carts.Add(cart);
        await ctx.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Carts(ctx).AddItemAsync(cart.Id, variant.Id, 1));
    }

    // --- Discount application ---

    // The listing shows "ahora = price - 30". Buying 3 must cost 3 x that price, and
    // three separate orders of 1 must not be cheaper than one order of 3.
    [Fact]
    public async Task FixedPromotion_IsPerUnit_SoListingCartAndOrderAgree()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var service = Promotions(ctx);
        await service.CreateAsync(
            "$30 off", DiscountType.Fixed, 30m,
            DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1), stackable: false, []);
        var evaluator = await service.BuildEvaluatorAsync();
        var productId = Guid.NewGuid();

        var listed = evaluator.Evaluate(null, null, null, productId, 100m)!;
        var oneOrderOfThree = evaluator.LineDiscount(null, null, null, productId, 300m, quantity: 3);
        var threeOrdersOfOne = 3 * evaluator.LineDiscount(null, null, null, productId, 100m, quantity: 1);

        Assert.Equal(70m, listed.DiscountedPrice);
        Assert.Equal(90m, oneOrderOfThree);
        Assert.Equal(oneOrderOfThree, threeOrdersOfOne);
    }

    [Fact]
    public async Task Checkout_OrderDiscount_EqualsSumOfLineDiscounts()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        // 33.333% off prices that don't divide evenly: rounding must not drift.
        ctx.Promotions.Add(new Promotion
        {
            Id = Guid.NewGuid(),
            Name = "third",
            DiscountType = DiscountType.Percentage,
            Value = 33.333m,
            StartsAt = DateTime.UtcNow.AddDays(-1),
            EndsAt = DateTime.UtcNow.AddDays(1),
        });
        var productA = await TestData.AddProductAsync(ctx, 199.99m);
        var productB = await TestData.AddProductAsync(ctx, 49.95m);
        var variantA = await TestData.AddVariantAsync(ctx, productA.Id, stock: 10);
        var variantB = await TestData.AddVariantAsync(ctx, productB.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variantA.Id, quantity: 3);
        ctx.CartItems.Add(new CartItem { Id = Guid.NewGuid(), CartId = cart.Id, VariantId = variantB.Id, Quantity = 7 });
        await ctx.SaveChangesAsync();

        var order = (await Orders(ctx).CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;

        Assert.Equal(order.Discount, ctx.OrderItems.Where(i => i.OrderId == order.Id).Sum(i => i.LineDiscount));
        Assert.True(order.Total > 0m);
    }

    [Theory]
    [InlineData(DiscountType.Percentage, 0)]
    [InlineData(DiscountType.Percentage, -10)]
    [InlineData(DiscountType.Percentage, 150)]
    [InlineData(DiscountType.Fixed, 0)]
    [InlineData(DiscountType.Fixed, -50)]
    public async Task CreatePromotion_WithNonsenseValue_IsRejected(DiscountType type, int value)
    {
        using var ctx = TestDbContextFactory.CreateContext();

        await Assert.ThrowsAsync<ArgumentException>(() => Promotions(ctx).CreateAsync(
            "bad", type, value, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1), stackable: false, []));

        Assert.Empty(ctx.Promotions);
    }

    // A negative value that got into the table anyway must not become a surcharge,
    // nor cancel out a legitimate discount it stacks with.
    [Fact]
    public async Task NegativePromotionValue_InDatabase_IsIgnored()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        ctx.Promotions.Add(new Promotion
        {
            Id = Guid.NewGuid(), Name = "neg", DiscountType = DiscountType.Fixed, Value = -500m, Stackable = true,
            StartsAt = DateTime.UtcNow.AddDays(-1), EndsAt = DateTime.UtcNow.AddDays(1),
        });
        ctx.Promotions.Add(new Promotion
        {
            Id = Guid.NewGuid(), Name = "10%", DiscountType = DiscountType.Percentage, Value = 10m,
            StartsAt = DateTime.UtcNow.AddDays(-1), EndsAt = DateTime.UtcNow.AddDays(1),
        });
        await ctx.SaveChangesAsync();

        var evaluator = await Promotions(ctx).BuildEvaluatorAsync();

        Assert.Equal(10m, evaluator.LineDiscount(null, null, null, Guid.NewGuid(), 100m));
    }

    // --- Payment state ---

    // "Approved" for less than the order costs must not mark it paid.
    [Fact]
    public async Task ConfirmPayment_AmountMismatch_LeavesOrderUnpaid()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 2);
        var service = Orders(ctx);
        var order = (await service.CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;

        await Assert.ThrowsAsync<PaymentAmountMismatchException>(
            () => service.ConfirmPaymentAsync(order.Id, approved: true, paidAmount: 1m));

        Assert.Equal(OrderStatus.PaymentPending, ctx.Orders.Single().Status);
        Assert.Equal(PaymentStatus.Pending, ctx.Payments.Single().Status);
        Assert.Empty(ctx.Invoices);

        // The exact amount is accepted.
        await service.ConfirmPaymentAsync(order.Id, approved: true, paidAmount: order.Total);
        Assert.Equal(OrderStatus.Paid, ctx.Orders.Single().Status);
    }

    // Setting "Paid" through the generic status endpoint must not skip the payment
    // record + invoice queue that the confirm-payment path performs.
    [Fact]
    public async Task UpdateStatus_ToPaid_RunsFullPaymentConfirmation()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 1);
        var service = Orders(ctx);
        var order = (await service.CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;

        await service.UpdateStatusAsync(order.Id, OrderStatus.Paid);

        Assert.Equal(PaymentStatus.Approved, ctx.Payments.Single(p => p.OrderId == order.Id).Status);
        Assert.Single(ctx.Invoices.Where(i => i.OrderId == order.Id));
    }

    // A failed payment releases the stock; retrying the payment must take it back,
    // otherwise the order could later be paid and shipped with nothing reserved.
    [Fact]
    public async Task RetryPayment_AfterFailure_ReservesStockAgain()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 4);
        var service = Orders(ctx);
        var order = (await service.CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;
        await service.ConfirmPaymentAsync(order.Id, approved: false);
        Assert.Equal(0, ctx.Inventories.Single().QuantityReserved);

        await service.UpdateStatusAsync(order.Id, OrderStatus.PaymentPending);

        Assert.Equal(4, ctx.Inventories.Single().QuantityReserved);
        Assert.Equal(PaymentStatus.Pending, ctx.Payments.Single(p => p.OrderId == order.Id).Status);
    }

    [Fact]
    public async Task ConfirmPayment_Replayed_DoesNotInvoiceTwice()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var customerId = Guid.NewGuid();
        var cart = await TestData.AddCartWithItemAsync(ctx, customerId, variant.Id, quantity: 1);
        var service = Orders(ctx);
        var order = (await service.CheckoutAsync(customerId, cart.Id, TestData.Pickup())).Order;
        await service.ConfirmPaymentAsync(order.Id, approved: true);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ConfirmPaymentAsync(order.Id, approved: true));

        Assert.Single(ctx.Invoices.Where(i => i.OrderId == order.Id));
    }
}
