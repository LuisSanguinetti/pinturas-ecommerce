using Backend.BusinessLogic.Common;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Catalog;

// List item enriched with the cheapest purchasable price (min over variants of
// PriceOverride ?? BasePrice), so listings can show "desde $X" honestly.
// PromoPrice/PromoName are populated when an active promotion applies to the product
// (the discounted MinPrice + the promotion's name), so listings can show antes/ahora.
public record ProductListing(Product Product, decimal MinPrice, decimal? PromoPrice = null, string? PromoName = null);

// Variant plus availability (boolean only — raw stock counts are not public).
public record VariantListing(Variant Variant, bool InStock);

public interface IProductService
{
    Task<PagedResult<ProductListing>> ListAsync(Guid? sectionId, Guid? categoryId, Guid? brandId, string? search, int page, int pageSize);
    Task<Product> GetByIdAsync(Guid id);

    // Single-product listing (min price + any active promotion) for the detail page.
    Task<ProductListing> GetListingAsync(Guid id);
    Task<Product> CreateAsync(string code, string name, string? description, Guid? sectionId, Guid? categoryId, Guid? brandId, decimal basePrice, decimal ivaRate, decimal imesiRate, string? imageUrl);
    Task<Product> UpdateAsync(Guid id, string name, string? description, Guid? sectionId, Guid? categoryId, Guid? brandId, decimal basePrice, decimal ivaRate, decimal imesiRate, string? imageUrl);
    Task DeleteAsync(Guid id);

    Task<IReadOnlyList<VariantListing>> ListVariantsAsync(Guid productId);
    Task<Variant> AddVariantAsync(Guid productId, string sku, string color, decimal sizeLiters, decimal? priceOverride, int initialStock);
    Task<Variant> UpdateVariantAsync(Guid variantId, string sku, string color, decimal sizeLiters, decimal? priceOverride);
    Task RemoveVariantAsync(Guid variantId);
    Task<Inventory> SetStockAsync(Guid variantId, int quantityOnHand);
}
