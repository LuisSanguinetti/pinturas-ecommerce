using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Carts;

// Display-ready cart line: keeps VariantId/Quantity plus denormalized product info
// so the storefront can render without extra lookups.
public record CartLine(
    Guid ItemId,
    Guid VariantId,
    Guid ProductId,
    string ProductName,
    string VariantLabel,
    decimal UnitPrice,
    int Quantity,
    string? ImageUrl);

public record CartView(Cart Cart, IReadOnlyList<CartLine> Items);

public interface ICartService
{
    Task<CartView> GetOrCreateCartAsync(Guid? customerId, Guid? cartToken);
    Task<CartView> AddItemAsync(Guid cartId, Guid variantId, int quantity);
    Task<CartView> UpdateItemQuantityAsync(Guid cartId, Guid itemId, int quantity);
    Task<CartView> RemoveItemAsync(Guid cartId, Guid itemId);

    // Merges an anonymous cart (matched by its session token) into the customer's
    // cart, so items added before signing in survive checkout. The anonymous cart is
    // removed afterward. Returns the customer's cart.
    Task<CartView> AdoptAnonymousCartAsync(Guid customerId, Guid cartToken);
}
