using Backend.BusinessLogic.Carts;
using Backend.Domain.Entities;

namespace Backend.Tests;

public class CartAdoptTests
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
    public async Task Adopt_MovesAnonymousItemsToCustomerCart_AndMergesQuantities()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var product = await TestData.AddProductAsync(ctx, 100m);
        var variantA = await TestData.AddVariantAsync(ctx, product.Id, stock: 50);
        var variantB = await TestData.AddVariantAsync(ctx, product.Id, stock: 50);
        var customerId = Guid.NewGuid();
        var cartToken = Guid.NewGuid();
        var service = CreateService(ctx);

        // Anonymous cart: 2 of A, 1 of B.
        var anon = await service.GetOrCreateCartAsync(null, cartToken);
        await service.AddItemAsync(anon.Cart.Id, variantA.Id, 2);
        await service.AddItemAsync(anon.Cart.Id, variantB.Id, 1);

        // Customer already has a cart with 3 of A.
        var customerCart = await service.GetOrCreateCartAsync(customerId, null);
        await service.AddItemAsync(customerCart.Cart.Id, variantA.Id, 3);

        var merged = await service.AdoptAnonymousCartAsync(customerId, cartToken);

        // A: 3 + 2 = 5 (merged), B: 1 (moved).
        Assert.Equal(2, merged.Items.Count);
        Assert.Equal(5, merged.Items.First(i => i.VariantId == variantA.Id).Quantity);
        Assert.Equal(1, merged.Items.First(i => i.VariantId == variantB.Id).Quantity);
        // Anonymous cart is gone.
        Assert.DoesNotContain(ctx.Carts, c => c.Id == anon.Cart.Id);
    }

    [Fact]
    public async Task PurgeStaleAnonymousCarts_RemovesOnlyOldAnonymousCarts()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var service = CreateService(ctx);

        var staleAnon = new Cart { Id = Guid.NewGuid(), CustomerId = null, SessionToken = Guid.NewGuid(), CreatedAt = DateTime.UtcNow.AddDays(-40) };
        var freshAnon = new Cart { Id = Guid.NewGuid(), CustomerId = null, SessionToken = Guid.NewGuid(), CreatedAt = DateTime.UtcNow };
        var oldCustomer = new Cart { Id = Guid.NewGuid(), CustomerId = Guid.NewGuid(), SessionToken = Guid.NewGuid(), CreatedAt = DateTime.UtcNow.AddDays(-40) };
        ctx.Carts.AddRange(staleAnon, freshAnon, oldCustomer);
        ctx.CartItems.Add(new CartItem { Id = Guid.NewGuid(), CartId = staleAnon.Id, VariantId = Guid.NewGuid(), Quantity = 1 });
        await ctx.SaveChangesAsync();

        var removed = await service.PurgeStaleAnonymousCartsAsync(TimeSpan.FromDays(30));

        Assert.Equal(1, removed);
        Assert.DoesNotContain(ctx.Carts, c => c.Id == staleAnon.Id);
        Assert.Empty(ctx.CartItems.Where(ci => ci.CartId == staleAnon.Id));
        Assert.Contains(ctx.Carts, c => c.Id == freshAnon.Id);
        Assert.Contains(ctx.Carts, c => c.Id == oldCustomer.Id); // customer carts are never purged
    }
}
