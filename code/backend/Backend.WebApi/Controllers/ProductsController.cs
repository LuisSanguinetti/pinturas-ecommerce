using Backend.BusinessLogic.Catalog;
using Backend.Domain.Entities;
using Backend.WebApi.Contracts;
using Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;

namespace Backend.WebApi.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(IProductService productService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<ProductResponse>>> List(
        [FromQuery] Guid? sectionId,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? brandId,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await productService.ListAsync(sectionId, categoryId, brandId, q, page, pageSize);
        return Ok(new PagedResponse<ProductResponse>(
            result.Items.Select(l => ToResponse(l.Product, l.MinPrice, l.PromoPrice, l.PromoName)).ToList(),
            result.Page, result.PageSize, result.Total));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductResponse>> GetById(Guid id)
    {
        var listing = await productService.GetListingAsync(id);
        return Ok(ToResponse(listing.Product, listing.MinPrice, listing.PromoPrice, listing.PromoName));
    }

    [HttpPost]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<ProductResponse>> Create(ProductRequest request)
    {
        var product = await productService.CreateAsync(
            request.Code, request.Name, request.Description, request.SectionId, request.CategoryId, request.BrandId,
            request.BasePrice, request.IvaRate, request.ImesiRate, request.ImageUrl);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, ToResponse(product));
    }

    [HttpPut("{id:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<ProductResponse>> Update(Guid id, ProductRequest request)
        => Ok(ToResponse(await productService.UpdateAsync(
            id, request.Name, request.Description, request.SectionId, request.CategoryId, request.BrandId,
            request.BasePrice, request.IvaRate, request.ImesiRate, request.ImageUrl)));

    [HttpDelete("{id:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<IActionResult> Delete(Guid id)
    {
        await productService.DeleteAsync(id);
        return NoContent();
    }

    [HttpGet("{productId:guid}/variants")]
    public async Task<ActionResult<IReadOnlyList<VariantResponse>>> ListVariants(Guid productId)
        => Ok((await productService.ListVariantsAsync(productId))
            .Select(l => ToResponse(l.Variant) with { InStock = l.InStock }));

    [HttpPost("{productId:guid}/variants")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<VariantResponse>> AddVariant(Guid productId, VariantRequest request)
    {
        var variant = await productService.AddVariantAsync(
            productId, request.Sku, request.Color, request.SizeLiters, request.PriceOverride, request.InitialStock);
        return CreatedAtAction(nameof(ListVariants), new { productId }, ToResponse(variant));
    }

    [HttpPut("variants/{variantId:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<VariantResponse>> UpdateVariant(Guid variantId, VariantRequest request)
        => Ok(ToResponse(await productService.UpdateVariantAsync(
            variantId, request.Sku, request.Color, request.SizeLiters, request.PriceOverride)));

    [HttpDelete("variants/{variantId:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<IActionResult> RemoveVariant(Guid variantId)
    {
        await productService.RemoveVariantAsync(variantId);
        return NoContent();
    }

    [HttpPut("variants/{variantId:guid}/stock")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<InventoryResponse>> SetStock(Guid variantId, SetStockRequest request)
    {
        var inventory = await productService.SetStockAsync(variantId, request.QuantityOnHand);
        return Ok(new InventoryResponse(inventory.VariantId, inventory.QuantityOnHand, inventory.QuantityReserved));
    }

    private static ProductResponse ToResponse(
        Product product, decimal? minPrice = null, decimal? promoPrice = null, string? promoName = null) => new(
        product.Id, product.Code, product.Name, product.Description,
        product.SectionId, product.CategoryId, product.BrandId, product.BasePrice, product.IvaRate, product.ImesiRate,
        product.ImageUrl, minPrice, promoPrice, promoName);

    private static VariantResponse ToResponse(Variant variant) => new(
        variant.Id, variant.ProductId, variant.Sku, variant.Color, variant.SizeLiters, variant.PriceOverride);
}
