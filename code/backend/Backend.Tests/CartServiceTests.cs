using Backend.BusinessLogic.Carts;
using Backend.Domain.Entities;

namespace Backend.Tests;

public class CartServiceTests
{
    private static CartService CreateService(Backend.DataAccess.Context.AppDbContext ctx)
        => new(
            TestDbContextFactory.Repo<Cart>(ctx),
            TestDbContextFactory.Repo<CartItem>(ctx),
            TestDbContextFactory.Repo<Variant>(ctx),
            TestDbContextFactory.Repo<Product>(ctx),
            TestDbContextFactory.Repo<Inventory>(ctx),
            new Backend.DataAccess.Repositories.UnitOfWork(ctx),
            new Backend.BusinessLogic.Promotions.PromotionService(
                TestDbContextFactory.Repo<Promotion>(ctx),
                TestDbContextFactory.Repo<PromotionTarget>(ctx),
                TestDbContextFactory.Repo<Category>(ctx),
                new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build()));

    [Fact]
    public async Task AddItem_WithinStock_AddsItem()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var cart = await TestData.AddCartWithItemAsync(ctx, Guid.NewGuid(), variant.Id, 0);
        ctx.CartItems.RemoveRange(ctx.CartItems);
        await ctx.SaveChangesAsync();

        var service = CreateService(ctx);
        var view = await service.AddItemAsync(cart.Id, variant.Id, 3);

        Assert.Single(view.Items);
        Assert.Equal(3, view.Items[0].Quantity);
    }

    [Fact]
    public async Task AddItem_ExceedingStock_Throws()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 2);
        var cart = new Cart { Id = Guid.NewGuid(), CustomerId = Guid.NewGuid(), SessionToken = Guid.NewGuid() };
        ctx.Carts.Add(cart);
        await ctx.SaveChangesAsync();

        var service = CreateService(ctx);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AddItemAsync(cart.Id, variant.Id, 5));
    }

    [Fact]
    public async Task RemoveItem_FromWrongCart_Throws()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, 100m);
        var variant = await TestData.AddVariantAsync(ctx, product.Id, stock: 10);
        var cart = await TestData.AddCartWithItemAsync(ctx, Guid.NewGuid(), variant.Id, 1);
        var otherCart = new Cart { Id = Guid.NewGuid(), CustomerId = Guid.NewGuid(), SessionToken = Guid.NewGuid() };
        ctx.Carts.Add(otherCart);
        await ctx.SaveChangesAsync();
        var itemId = ctx.CartItems.First().Id;

        var service = CreateService(ctx);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.RemoveItemAsync(otherCart.Id, itemId));
    }
}
