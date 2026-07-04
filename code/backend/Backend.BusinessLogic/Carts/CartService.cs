using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Carts;

public class CartService(
    IRepository<Cart> carts,
    IRepository<CartItem> cartItems,
    IRepository<Variant> variants) : ICartService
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
        if (existingItem is not null)
        {
            existingItem.Quantity += quantity;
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

    private async Task<CartItem> GetOwnedItemAsync(Guid cartId, Guid itemId)
    {
        var item = await cartItems.GetByIdAsync(itemId) ?? throw new KeyNotFoundException($"Cart item '{itemId}' not found.");
        if (item.CartId != cartId)
        {
            throw new KeyNotFoundException($"Cart item '{itemId}' not found.");
        }

        return item;
    }

    private async Task<CartView> LoadViewAsync(Cart cart)
    {
        var items = await cartItems.FindAsync(ci => ci.CartId == cart.Id);
        return new CartView(cart, items);
    }
}
