using Backend.BusinessLogic.Promotions;
using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Carts;

public class CartService(
    IRepository<Cart> carts,
    IRepository<CartItem> cartItems,
    IRepository<Variant> variants,
    IRepository<Product> products,
    IRepository<Inventory> inventories,
    IUnitOfWork unitOfWork,
    IPromotionService promotionService) : ICartService
{
    public async Task<CartView> GetOrCreateCartAsync(Guid? customerId, Guid? cartToken)
    {
        Cart? cart = null;

        if (customerId is not null)
        {
            cart = (await carts.FindAsync(c => c.CustomerId == customerId)).FirstOrDefault();
        }
        else if (cartToken is not null)
        {
            cart = (await carts.FindAsync(c => c.CustomerId == null && c.SessionToken == cartToken)).FirstOrDefault();
        }

        if (cart is null)
        {
            cart = new Cart
            {
                Id = Guid.NewGuid(),
                CustomerId = customerId,
                SessionToken = cartToken ?? Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow,
            };
            await carts.AddAsync(cart);
            await carts.SaveChangesAsync();
        }

        return await LoadViewAsync(cart);
    }

    public async Task<CartView> AddItemAsync(Guid cartId, Guid variantId, int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        }

        var cart = await carts.GetByIdAsync(cartId) ?? throw new KeyNotFoundException($"Cart '{cartId}' not found.");
        _ = await variants.GetByIdAsync(variantId) ?? throw new KeyNotFoundException($"Variant '{variantId}' not found.");

        var existingItem = (await cartItems.FindAsync(ci => ci.CartId == cartId && ci.VariantId == variantId)).FirstOrDefault();
        var resultingQuantity = (existingItem?.Quantity ?? 0) + quantity;
        await EnsureStockAvailableAsync(variantId, resultingQuantity);

        if (existingItem is not null)
        {
            existingItem.Quantity = resultingQuantity;
            cartItems.Update(existingItem);
        }
        else
        {
            await cartItems.AddAsync(new CartItem
            {
                Id = Guid.NewGuid(),
                CartId = cartId,
                VariantId = variantId,
                Quantity = quantity,
            });
        }

        await cartItems.SaveChangesAsync();
        return await LoadViewAsync(cart);
    }

    public async Task<CartView> UpdateItemQuantityAsync(Guid cartId, Guid itemId, int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        }

        var cart = await carts.GetByIdAsync(cartId) ?? throw new KeyNotFoundException($"Cart '{cartId}' not found.");
        var item = await GetOwnedItemAsync(cartId, itemId);
        await EnsureStockAvailableAsync(item.VariantId, quantity);

        item.Quantity = quantity;
        cartItems.Update(item);
        await cartItems.SaveChangesAsync();
        return await LoadViewAsync(cart);
    }

    public async Task<CartView> RemoveItemAsync(Guid cartId, Guid itemId)
    {
        var cart = await carts.GetByIdAsync(cartId) ?? throw new KeyNotFoundException($"Cart '{cartId}' not found.");
        var item = await GetOwnedItemAsync(cartId, itemId);

        cartItems.Remove(item);
        await cartItems.SaveChangesAsync();
        return await LoadViewAsync(cart);
    }

    public async Task<CartView> AdoptAnonymousCartAsync(Guid customerId, Guid cartToken)
    {
        var customerCart = (await GetOrCreateCartAsync(customerId, null)).Cart;

        var anonymous = (await carts.FindAsync(c => c.CustomerId == null && c.SessionToken == cartToken)).FirstOrDefault();
        if (anonymous is null || anonymous.Id == customerCart.Id)
        {
            return await LoadViewAsync(customerCart);
        }

        var anonymousItems = await cartItems.FindAsync(ci => ci.CartId == anonymous.Id);
        var customerItems = await cartItems.FindAsync(ci => ci.CartId == customerCart.Id);

        foreach (var item in anonymousItems)
        {
            // Cap the merged quantity at available stock so a login-time merge can't
            // create an oversold cart (checkout would otherwise reject it later).
            var available = await AvailableStockAsync(item.VariantId);
            var match = customerItems.FirstOrDefault(ci => ci.VariantId == item.VariantId);
            if (match is not null)
            {
                match.Quantity = Math.Min(match.Quantity + item.Quantity, available);
                if (match.Quantity <= 0)
                {
                    cartItems.Remove(match);
                }
                else
                {
                    cartItems.Update(match);
                }

                cartItems.Remove(item);
            }
            else
            {
                var quantity = Math.Min(item.Quantity, available);
                if (quantity <= 0)
                {
                    cartItems.Remove(item);
                }
                else
                {
                    item.Quantity = quantity;
                    item.CartId = customerCart.Id;
                    cartItems.Update(item);
                }
            }
        }

        carts.Remove(anonymous);
        await cartItems.SaveChangesAsync();
        return await LoadViewAsync(customerCart);
    }

    public async Task<int> PurgeStaleAnonymousCartsAsync(TimeSpan olderThan)
    {
        var cutoff = DateTime.UtcNow - olderThan;
        var stale = await carts.FindAsync(c => c.CustomerId == null && c.CreatedAt < cutoff);
        var staleIds = stale.Select(c => c.Id).ToHashSet();

        if (staleIds.Count == 0)
        {
            return 0;
        }

        // Delete items then carts atomically so a failure between them can't leave
        // orphaned rows.
        var deleted = 0;
        await unitOfWork.ExecuteAsync(async () =>
        {
            await cartItems.DeleteWhereAsync(ci => staleIds.Contains(ci.CartId));
            deleted = await carts.DeleteWhereAsync(c => staleIds.Contains(c.Id));
        });
        return deleted;
    }

    // Soft availability check at cart time. The authoritative reservation (with the
    // xmin concurrency guard) still happens at checkout in OrderService — this just
    // gives shoppers early feedback instead of failing only at the end.
    private async Task EnsureStockAvailableAsync(Guid variantId, int requestedQuantity)
    {
        var inventory = (await inventories.FindAsync(i => i.VariantId == variantId)).FirstOrDefault();
        if (inventory is null)
        {
            return;
        }

        var available = inventory.QuantityOnHand - inventory.QuantityReserved;
        if (requestedQuantity > available)
        {
            throw new InvalidOperationException($"Only {available} unit(s) available for variant '{variantId}'.");
        }
    }

    // Sellable units for a variant (on-hand minus reserved). No inventory row =
    // untracked = treated as unlimited so it isn't force-clamped to zero.
    private async Task<int> AvailableStockAsync(Guid variantId)
    {
        var inventory = (await inventories.FindAsync(i => i.VariantId == variantId)).FirstOrDefault();
        return inventory is null ? int.MaxValue : Math.Max(0, inventory.QuantityOnHand - inventory.QuantityReserved);
    }

    private async Task<CartItem> GetOwnedItemAsync(Guid cartId, Guid itemId)
    {
        var item = await cartItems.GetByIdAsync(itemId) ?? throw new KeyNotFoundException($"Cart item '{itemId}' not found.");
        if (item.CartId != cartId)
        {
            throw new KeyNotFoundException($"Cart item '{itemId}' not found.");
        }

        return item;
    }

    // Builds display-ready cart lines (product name, presentation label, unit price,
    // image) so the storefront can render the cart without extra lookups.
    private async Task<CartView> LoadViewAsync(Cart cart)
    {
        var items = await cartItems.FindAsync(ci => ci.CartId == cart.Id);
        var lines = new List<CartLine>(items.Count);
        var promotions = await promotionService.BuildEvaluatorAsync();

        foreach (var item in items)
        {
            var variant = await variants.GetByIdAsync(item.VariantId);
            var product = variant is not null ? await products.GetByIdAsync(variant.ProductId) : null;

            var unitPrice = variant?.PriceOverride ?? product?.BasePrice ?? 0m;
            var label = variant is not null ? $"{variant.Color} · {variant.SizeLiters} L" : string.Empty;

            var lineDiscount = product is not null
                ? promotions.LineDiscount(
                    product.SectionId, product.CategoryId, product.BrandId, product.Id, unitPrice * item.Quantity)
                : 0m;

            lines.Add(new CartLine(
                item.Id,
                item.VariantId,
                variant?.ProductId ?? Guid.Empty,
                product?.Name ?? "(producto)",
                label,
                unitPrice,
                item.Quantity,
                product?.ImageUrl,
                decimal.Round(lineDiscount, 2)));
        }

        return new CartView(cart, lines);
    }
}
