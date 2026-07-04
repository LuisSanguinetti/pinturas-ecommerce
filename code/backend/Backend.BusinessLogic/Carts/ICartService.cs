using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Carts;

public record CartView(Cart Cart, IReadOnlyList<CartItem> Items);

public interface ICartService
{
    Task<CartView> GetOrCreateCartAsync(Guid? customerId, Guid? cartToken);
    Task<CartView> AddItemAsync(Guid cartId, Guid variantId, int quantity);
    Task<CartView> UpdateItemQuantityAsync(Guid cartId, Guid itemId, int quantity);
    Task<CartView> RemoveItemAsync(Guid cartId, Guid itemId);
}
