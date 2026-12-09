using System.ComponentModel.DataAnnotations;

namespace Backend.WebApi.Contracts;

public record SectionRequest(
    [Required] string Name,
    [Required] string Slug);

public record SectionResponse(Guid Id, string Name, string Slug);

public record CategoryRequest(
    [Required] string Name,
    [Required] string Slug,
    Guid? ParentCategoryId,
    Guid? SectionId);

public record CategoryResponse(Guid Id, string Name, string Slug, Guid? ParentCategoryId, Guid? SectionId);

public record BrandRequest([Required] string Name);

public record BrandResponse(Guid Id, string Name);

public record ProductRequest(
    [Required] string Code,
    [Required] string Name,
    string? Description,
    Guid? SectionId,
    Guid? CategoryId,
    Guid? BrandId,
    [Range(0, double.MaxValue)] decimal BasePrice,
    [Range(0, 1)] decimal IvaRate,
    [Range(0, 1)] decimal ImesiRate,
    string? ImageUrl);

public record ProductResponse(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    Guid? SectionId,
    Guid? CategoryId,
    Guid? BrandId,
    decimal BasePrice,
    decimal IvaRate,
    decimal ImesiRate,
    string? ImageUrl,
    // Cheapest purchasable price across variants; only populated on list responses.
    decimal? MinPrice = null,
    // When an active promotion applies: the discounted price and the promotion name,
    // so the storefront can show antes (MinPrice) / ahora (PromoPrice). Null otherwise.
    decimal? PromoPrice = null,
    string? PromoName = null);

public record VariantRequest(
    [Required] string Sku,
    [Required] string Color,
    [Range(0, double.MaxValue)] decimal SizeLiters,
    // Optional; when set it IS the selling price, so it can never be zero or negative.
    [Range(0.01, double.MaxValue)] decimal? PriceOverride,
    [Range(0, int.MaxValue)] int InitialStock = 0);

public record VariantResponse(
    Guid Id,
    Guid ProductId,
    string Sku,
    string Color,
    decimal SizeLiters,
    decimal? PriceOverride,
    // Availability flag (never raw counts); only populated on the list endpoint.
    bool? InStock = null);

public record SetStockRequest([Range(0, int.MaxValue)] int QuantityOnHand);

public record InventoryResponse(Guid VariantId, int QuantityOnHand, int QuantityReserved);

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);
