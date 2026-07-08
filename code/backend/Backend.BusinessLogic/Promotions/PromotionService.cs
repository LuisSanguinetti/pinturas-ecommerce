using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace Backend.BusinessLogic.Promotions;

public class PromotionService(
    IRepository<Promotion> promotions,
    IRepository<PromotionTarget> promotionTargets,
    IRepository<Category> categories,
    IConfiguration configuration) : IPromotionService
{
    // Builds an evaluator over currently-active promotions + their targets + the
    // category hierarchy. Reused across many products without more DB round-trips.
    public async Task<PromotionEvaluator> BuildEvaluatorAsync()
    {
        var now = DateTime.UtcNow;
        var active = await promotions.FindAsync(p => p.StartsAt <= now && p.EndsAt >= now);
        var activeIds = active.Select(p => p.Id).ToHashSet();
        var targets = await promotionTargets.FindAsync(t => activeIds.Contains(t.PromotionId));
        var allCategories = await categories.GetAllAsync();
        var parentMap = allCategories.ToDictionary(c => c.Id, c => c.ParentCategoryId);

        // Optional business cap on total stacked discount (default 100 = up to free).
        // Set Promotions:MaxDiscountPercent (e.g. 60) to stop misconfigured stacking
        // from ever making items too cheap.
        var maxPercent = decimal.TryParse(
            configuration["Promotions:MaxDiscountPercent"],
            System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture,
            out var configured)
            ? configured
            : 100m;
        return new PromotionEvaluator(active, targets, parentMap, maxPercent / 100m);
    }

    public async Task<IReadOnlyList<Promotion>> ListActiveAsync()
    {
        var now = DateTime.UtcNow;
        return await promotions.FindAsync(p => p.StartsAt <= now && p.EndsAt >= now);
    }

    public Task<IReadOnlyList<Promotion>> ListAllAsync() => promotions.GetAllAsync();

    public async Task<decimal> CalculateBestDiscountAsync(decimal subtotal)
    {
        if (subtotal <= 0)
        {
            return 0m;
        }

        var active = await ListActiveAsync();
        if (active.Count == 0)
        {
            return 0m;
        }

        // DiscountType.Percentage: Value is a whole-number percent (e.g. 15 => 15%).
        // DiscountType.Fixed:      Value is an absolute currency amount.
        var best = active
            .Select(p => p.DiscountType == DiscountType.Percentage
                ? subtotal * (p.Value / 100m)
                : p.Value)
            .DefaultIfEmpty(0m)
            .Max();

        return Math.Clamp(best, 0m, subtotal);
    }

    public async Task<Promotion> GetByIdAsync(Guid id)
        => await promotions.GetByIdAsync(id) ?? throw new KeyNotFoundException($"Promotion '{id}' not found.");

    public async Task<Promotion> CreateAsync(string name, DiscountType discountType, decimal value, DateTime startsAt, DateTime endsAt)
    {
        if (endsAt <= startsAt)
        {
            throw new ArgumentException("EndsAt must be after StartsAt.");
        }

        var promotion = new Promotion
        {
            Id = Guid.NewGuid(),
            Name = name,
            DiscountType = discountType,
            Value = value,
            StartsAt = startsAt,
            EndsAt = endsAt,
        };

        await promotions.AddAsync(promotion);
        await promotions.SaveChangesAsync();
        return promotion;
    }

    public async Task<Promotion> UpdateAsync(Guid id, string name, DiscountType discountType, decimal value, DateTime startsAt, DateTime endsAt)
    {
        if (endsAt <= startsAt)
        {
            throw new ArgumentException("EndsAt must be after StartsAt.");
        }

        var promotion = await GetByIdAsync(id);
        promotion.Name = name;
        promotion.DiscountType = discountType;
        promotion.Value = value;
        promotion.StartsAt = startsAt;
        promotion.EndsAt = endsAt;

        promotions.Update(promotion);
        await promotions.SaveChangesAsync();
        return promotion;
    }

    public async Task DeleteAsync(Guid id)
    {
        var promotion = await GetByIdAsync(id);
        promotions.Remove(promotion);
        await promotions.SaveChangesAsync();
    }
}
