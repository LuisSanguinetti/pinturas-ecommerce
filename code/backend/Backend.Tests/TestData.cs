using Backend.BusinessLogic.Orders;
using Backend.DataAccess.Context;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Tests;

// Small seeding helpers so tests read clearly.
internal static class TestData
{
    // Minimal valid fulfilment info for checkout tests.
    public static CheckoutInfo Pickup() => new(DeliveryMethod.Pickup, "099 123 456", null, null, null);

    public static async Task<Product> AddProductAsync(
        AppDbContext ctx, decimal basePrice, decimal ivaRate = 0.22m, decimal imesiRate = 0m, string? code = null)
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Code = code ?? $"P-{Guid.NewGuid():N}"[..8],
            Name = "Test Paint",
            BasePrice = basePrice,
            IvaRate = ivaRate,
            ImesiRate = imesiRate,
        };
        ctx.Products.Add(product);
        await ctx.SaveChangesAsync();
        return product;
    }

    public static async Task<Variant> AddVariantAsync(
        AppDbContext ctx, Guid productId, int stock, decimal? priceOverride = null)
    {
        var variant = new Variant
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            Sku = $"SKU-{Guid.NewGuid():N}"[..10],
            Color = "White",
            SizeLiters = 4m,
            PriceOverride = priceOverride,
        };
        ctx.Variants.Add(variant);
        ctx.Inventories.Add(new Inventory
        {
            Id = Guid.NewGuid(),
            VariantId = variant.Id,
            QuantityOnHand = stock,
            QuantityReserved = 0,
        });
        await ctx.SaveChangesAsync();
        return variant;
    }

    public static async Task<Cart> AddCartWithItemAsync(AppDbContext ctx, Guid customerId, Guid variantId, int quantity)
    {
        var cart = new Cart { Id = Guid.NewGuid(), CustomerId = customerId, SessionToken = Guid.NewGuid() };
        ctx.Carts.Add(cart);
        ctx.CartItems.Add(new CartItem
        {
            Id = Guid.NewGuid(),
            CartId = cart.Id,
            VariantId = variantId,
            Quantity = quantity,
        });
        await ctx.SaveChangesAsync();
        return cart;
    }
}
