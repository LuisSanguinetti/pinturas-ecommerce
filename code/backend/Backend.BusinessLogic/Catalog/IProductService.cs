using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Catalog;

public interface IProductService
{
    Task<IReadOnlyList<Product>> ListAsync(Guid? categoryId, Guid? brandId);
    Task<Product> GetByIdAsync(Guid id);
    Task<Product> CreateAsync(string code, string name, string? description, Guid categoryId, Guid brandId, decimal basePrice, decimal ivaRate, decimal imesiRate);
    Task<Product> UpdateAsync(Guid id, string name, string? description, Guid categoryId, Guid brandId, decimal basePrice, decimal ivaRate, decimal imesiRate);
    Task DeleteAsync(Guid id);

    Task<IReadOnlyList<Variant>> ListVariantsAsync(Guid productId);
    Task<Variant> AddVariantAsync(Guid productId, string sku, string color, decimal sizeLiters, decimal? priceOverride, int initialStock);
    Task<Variant> UpdateVariantAsync(Guid variantId, string sku, string color, decimal sizeLiters, decimal? priceOverride);
    Task RemoveVariantAsync(Guid variantId);
    Task<Inventory> SetStockAsync(Guid variantId, int quantityOnHand);
}
