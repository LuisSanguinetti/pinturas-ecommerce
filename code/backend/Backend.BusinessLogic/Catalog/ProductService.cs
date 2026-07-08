using Backend.BusinessLogic.Common;
using Backend.BusinessLogic.Promotions;
using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Backend.BusinessLogic.Catalog;

public class ProductService(
    IRepository<Product> products,
    IRepository<Variant> variants,
    IRepository<Inventory> inventories,
    IPromotionService promotionService) : IProductService
{
    private const int MaxPageSize = 100;

    public async Task<PagedResult<ProductListing>> ListAsync(Guid? sectionId, Guid? categoryId, Guid? brandId, string? search, int page, int pageSize)
    {
        page = page < 1 ? 1 : page;
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var searchLower = string.IsNullOrWhiteSpace(search) ? null : search.Trim().ToLower();

        var (items, total) = await products.GetPagedAsync(
            p => (sectionId == null || p.SectionId == sectionId) &&
                 (categoryId == null || p.CategoryId == categoryId) &&
                 (brandId == null || p.BrandId == brandId) &&
                 (searchLower == null || p.Name.ToLower().Contains(searchLower)),
            p => p.Code,
            page,
            pageSize);

        // One extra query for the page's variants to compute the cheapest real price.
        var productIds = items.Select(p => p.Id).ToList();
        var pageVariants = await variants.FindAsync(v => productIds.Contains(v.ProductId));

        // Active promotions, resolved per product to show antes/ahora on listings.
        var promotions = await promotionService.BuildEvaluatorAsync();

        var listings = items
            .Select(p =>
            {
                var prices = pageVariants
                    .Where(v => v.ProductId == p.Id)
                    .Select(v => v.PriceOverride ?? p.BasePrice)
                    .ToList();
                var minPrice = prices.Count > 0 ? prices.Min() : p.BasePrice;
                var match = promotions.Evaluate(p.SectionId, p.CategoryId, p.BrandId, p.Id, minPrice);
                return new ProductListing(p, minPrice, match?.DiscountedPrice, match?.PromotionName);
            })
            .ToList();

        return new PagedResult<ProductListing>(listings, page, pageSize, total);
    }

    public async Task<Product> GetByIdAsync(Guid id)
        => await products.GetByIdAsync(id) ?? throw new KeyNotFoundException($"Product '{id}' not found.");

    public async Task<ProductListing> GetListingAsync(Guid id)
    {
        var product = await GetByIdAsync(id);
        var productVariants = await variants.FindAsync(v => v.ProductId == id);
        var prices = productVariants.Select(v => v.PriceOverride ?? product.BasePrice).ToList();
        var minPrice = prices.Count > 0 ? prices.Min() : product.BasePrice;

        var promotions = await promotionService.BuildEvaluatorAsync();
        var match = promotions.Evaluate(product.SectionId, product.CategoryId, product.BrandId, product.Id, minPrice);
        return new ProductListing(product, minPrice, match?.DiscountedPrice, match?.PromotionName);
    }

    public async Task<Product> CreateAsync(string code, string name, string? description, Guid? sectionId, Guid? categoryId, Guid? brandId, decimal basePrice, decimal ivaRate, decimal imesiRate, string? imageUrl)
    {
        var existing = await products.FindAsync(p => p.Code == code);
        if (existing.Count > 0)
        {
            throw new InvalidOperationException($"A product with code '{code}' already exists.");
        }

        var product = new Product
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = name,
            Description = description,
            SectionId = sectionId,
            CategoryId = categoryId,
            BrandId = brandId,
            BasePrice = basePrice,
            IvaRate = ivaRate,
            ImesiRate = imesiRate,
            ImageUrl = imageUrl,
        };

        await products.AddAsync(product);
        try
        {
            await products.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Concurrent create raced past the pre-check; surface the same 409.
            throw new InvalidOperationException($"A product with code '{code}' already exists.");
        }

        return product;
    }

    // Postgres unique-index violation (SQLSTATE 23505).
    private static bool IsUniqueViolation(DbUpdateException ex)
        => ex.InnerException is Npgsql.PostgresException { SqlState: "23505" };

    public async Task<Product> UpdateAsync(Guid id, string name, string? description, Guid? sectionId, Guid? categoryId, Guid? brandId, decimal basePrice, decimal ivaRate, decimal imesiRate, string? imageUrl)
    {
        var product = await GetByIdAsync(id);
        product.Name = name;
        product.Description = description;
        product.SectionId = sectionId;
        product.CategoryId = categoryId;
        product.BrandId = brandId;
        product.BasePrice = basePrice;
        product.IvaRate = ivaRate;
        product.ImesiRate = imesiRate;
        product.ImageUrl = imageUrl;

        products.Update(product);
        await products.SaveChangesAsync();
        return product;
    }

    public async Task DeleteAsync(Guid id)
    {
        var product = await GetByIdAsync(id);
        products.Remove(product);
        await products.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<VariantListing>> ListVariantsAsync(Guid productId)
    {
        var productVariants = await variants.FindAsync(v => v.ProductId == productId);
        var variantIds = productVariants.Select(v => v.Id).ToList();
        var stocks = await inventories.FindAsync(i => variantIds.Contains(i.VariantId));

        return productVariants
            .Select(v =>
            {
                var inventory = stocks.FirstOrDefault(i => i.VariantId == v.Id);
                var inStock = inventory is not null && inventory.QuantityOnHand - inventory.QuantityReserved > 0;
                return new VariantListing(v, inStock);
            })
            .ToList();
    }

    public async Task<Variant> AddVariantAsync(Guid productId, string sku, string color, decimal sizeLiters, decimal? priceOverride, int initialStock)
    {
        _ = await GetByIdAsync(productId);

        var variant = new Variant
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            Sku = sku,
            Color = color,
            SizeLiters = sizeLiters,
            PriceOverride = priceOverride,
        };
        await variants.AddAsync(variant);

        var inventory = new Inventory
        {
            Id = Guid.NewGuid(),
            VariantId = variant.Id,
            QuantityOnHand = initialStock,
            QuantityReserved = 0,
        };
        await inventories.AddAsync(inventory);

        await variants.SaveChangesAsync();
        return variant;
    }

    public async Task<Variant> UpdateVariantAsync(Guid variantId, string sku, string color, decimal sizeLiters, decimal? priceOverride)
    {
        var variant = await variants.GetByIdAsync(variantId)
            ?? throw new KeyNotFoundException($"Variant '{variantId}' not found.");

        variant.Sku = sku;
        variant.Color = color;
        variant.SizeLiters = sizeLiters;
        variant.PriceOverride = priceOverride;

        variants.Update(variant);
        await variants.SaveChangesAsync();
        return variant;
    }

    public async Task RemoveVariantAsync(Guid variantId)
    {
        var variant = await variants.GetByIdAsync(variantId)
            ?? throw new KeyNotFoundException($"Variant '{variantId}' not found.");

        variants.Remove(variant);
        await variants.SaveChangesAsync();
    }

    public async Task<Inventory> SetStockAsync(Guid variantId, int quantityOnHand)
    {
        var inventory = (await inventories.FindAsync(i => i.VariantId == variantId)).FirstOrDefault()
            ?? throw new KeyNotFoundException($"Inventory for variant '{variantId}' not found.");

        // Never allow on-hand below what's already reserved by pending orders —
        // available stock would go negative and wedge cart/checkout math.
        if (quantityOnHand < inventory.QuantityReserved)
        {
            throw new InvalidOperationException(
                $"Cannot set stock to {quantityOnHand}: {inventory.QuantityReserved} unit(s) are reserved by pending orders.");
        }

        inventory.QuantityOnHand = quantityOnHand;
        inventories.Update(inventory);
        await inventories.SaveChangesAsync();
        return inventory;
    }
}
