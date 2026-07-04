using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.BusinessLogic.Promotions;

public class PromotionService(IRepository<Promotion> promotions) : IPromotionService
{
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
