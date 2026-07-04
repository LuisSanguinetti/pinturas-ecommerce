using Backend.BusinessLogic.Common;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Catalog;

public interface IProductService
{
    Task<PagedResult<Product>> ListAsync(Guid? sectionId, Guid? categoryId, Guid? brandId, int page, int pageSize);
    Task<Product> GetByIdAsync(Guid id);
    Task<Product> CreateAsync(string code, string name, string? description, Guid? sectionId, Guid? categoryId, Guid? brandId, decimal basePrice, decimal ivaRate, decimal imesiRate, string? imageUrl);
    Task<Product> UpdateAsync(Guid id, string name, string? description, Guid? sectionId, Guid? categoryId, Guid? brandId, decimal basePrice, decimal ivaRate, decimal imesiRate, string? imageUrl);
    Task DeleteAsync(Guid id);

    Task<IReadOnlyList<Variant>> ListVariantsAsync(Guid productId);
    Task<Variant> AddVariantAsync(Guid productId, string sku, string color, decimal sizeLiters, decimal? priceOverride, int initialStock);
    Task<Variant> UpdateVariantAsync(Guid variantId, string sku, string color, decimal sizeLiters, decimal? priceOverride);
    Task RemoveVariantAsync(Guid variantId);
    Task<Inventory> SetStockAsync(Guid variantId, int quantityOnHand);
}
