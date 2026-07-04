using System.ComponentModel.DataAnnotations;

namespace Backend.WebApi.Contracts;

public record SectionRequest(
    [property: Required] string Name,
    [property: Required] string Slug);

public record SectionResponse(Guid Id, string Name, string Slug);

public record CategoryRequest(
    [property: Required] string Name,
    [property: Required] string Slug,
    Guid? ParentCategoryId,
    Guid? SectionId);

public record CategoryResponse(Guid Id, string Name, string Slug, Guid? ParentCategoryId, Guid? SectionId);

public record BrandRequest([property: Required] string Name);

public record BrandResponse(Guid Id, string Name);

public record ProductRequest(
    [property: Required] string Code,
    [property: Required] string Name,
    string? Description,
    Guid? SectionId,
    Guid? CategoryId,
    Guid? BrandId,
    [property: Range(0, double.MaxValue)] decimal BasePrice,
    [property: Range(0, 1)] decimal IvaRate,
    [property: Range(0, 1)] decimal ImesiRate,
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
    string? ImageUrl);

public record VariantRequest(
    [property: Required] string Sku,
    [property: Required] string Color,
    [property: Range(0, double.MaxValue)] decimal SizeLiters,
    decimal? PriceOverride,
    [property: Range(0, int.MaxValue)] int InitialStock = 0);

public record VariantResponse(
    Guid Id,
    Guid ProductId,
    string Sku,
    string Color,
    decimal SizeLiters,
    decimal? PriceOverride);

public record SetStockRequest([property: Range(0, int.MaxValue)] int QuantityOnHand);

public record InventoryResponse(Guid VariantId, int QuantityOnHand, int QuantityReserved);

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);
