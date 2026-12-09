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
        var active = await promotions.FindAsync(p => p.StartsAt <= now && p.EndsAt >= now);
        return await AttachTargetsAsync(active);
    }

    public async Task<IReadOnlyList<Promotion>> ListAllAsync()
        => await AttachTargetsAsync(await promotions.GetAllAsync());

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
    {
        var promotion = await promotions.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Promotion '{id}' not found.");
        promotion.Targets = (await promotionTargets.FindAsync(t => t.PromotionId == id)).ToList();
        return promotion;
    }

    public async Task<Promotion> CreateAsync(
        string name,
        DiscountType discountType,
        decimal value,
        DateTime startsAt,
        DateTime endsAt,
        bool stackable,
        IReadOnlyList<PromotionTargetInput> targets)
    {
        if (endsAt <= startsAt)
        {
            throw new ArgumentException("EndsAt must be after StartsAt.");
        }
        ValidateValue(discountType, value);
        ValidateTargets(targets);

        var promotion = new Promotion
        {
            Id = Guid.NewGuid(),
            Name = name,
            DiscountType = discountType,
            Value = value,
            StartsAt = ToUtc(startsAt),
            EndsAt = ToUtc(endsAt),
            Stackable = stackable,
        };

        await promotions.AddAsync(promotion);
        foreach (var target in ToEntities(promotion.Id, targets))
        {
            promotion.Targets.Add(target);
            await promotionTargets.AddAsync(target);
        }

        await promotions.SaveChangesAsync();
        return promotion;
    }

    public async Task<Promotion> UpdateAsync(
        Guid id,
        string name,
        DiscountType discountType,
        decimal value,
        DateTime startsAt,
        DateTime endsAt,
        bool stackable,
        IReadOnlyList<PromotionTargetInput> targets)
    {
        if (endsAt <= startsAt)
        {
            throw new ArgumentException("EndsAt must be after StartsAt.");
        }
        ValidateValue(discountType, value);
        ValidateTargets(targets);

        var promotion = await promotions.GetByIdAsync(id)
            ?? throw new KeyNotFoundException($"Promotion '{id}' not found.");
        promotion.Name = name;
        promotion.DiscountType = discountType;
        promotion.Value = value;
        promotion.StartsAt = ToUtc(startsAt);
        promotion.EndsAt = ToUtc(endsAt);
        promotion.Stackable = stackable;

        // Swap targets via the change tracker (not ExecuteDelete) so the whole update
        // — remove old targets, add new, update the promotion — commits in ONE
        // SaveChanges. Otherwise a failure could delete the targets without re-adding.
        var existingTargets = await promotionTargets.FindAsync(t => t.PromotionId == id);
        foreach (var existing in existingTargets)
        {
            promotionTargets.Remove(existing);
        }

        promotion.Targets.Clear();
        foreach (var target in ToEntities(id, targets))
        {
            promotion.Targets.Add(target);
            await promotionTargets.AddAsync(target);
        }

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

    private async Task<IReadOnlyList<Promotion>> AttachTargetsAsync(IReadOnlyList<Promotion> source)
    {
        var ids = source.Select(p => p.Id).ToHashSet();
        if (ids.Count == 0)
        {
            return source;
        }

        var targets = await promotionTargets.FindAsync(t => ids.Contains(t.PromotionId));
        var byPromotion = targets
            .GroupBy(t => t.PromotionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var promotion in source)
        {
            promotion.Targets = byPromotion.GetValueOrDefault(promotion.Id) ?? new List<PromotionTarget>();
        }

        return source;
    }

    // Client-supplied dates may arrive as Local/Unspecified; Postgres `timestamptz`
    // requires UTC. Normalize so a non-UTC date can't 500 the write.
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };

    // Rejects values that can only be a typo: a discount of nothing, a negative one
    // (a hidden surcharge) or more than 100%.
    private static void ValidateValue(DiscountType discountType, decimal value)
    {
        if (value <= 0m)
        {
            throw new ArgumentException("The discount value must be greater than zero.");
        }

        if (discountType == DiscountType.Percentage && value > 100m)
        {
            throw new ArgumentException("A percentage discount cannot exceed 100.");
        }
    }

    private static void ValidateTargets(IReadOnlyList<PromotionTargetInput> targets)
    {
        foreach (var target in targets)
        {
            if (!Enum.IsDefined(target.TargetType))
            {
                throw new ArgumentException($"'{(int)target.TargetType}' is not a valid promotion target type.");
            }

            if (target.TargetType != PromotionTargetType.All && target.TargetId is null)
            {
                throw new ArgumentException("TargetId is required for scoped promotion targets.");
            }
        }
    }

    private static IEnumerable<PromotionTarget> ToEntities(
        Guid promotionId,
        IReadOnlyList<PromotionTargetInput> targets)
        => targets.Select(t => new PromotionTarget
        {
            Id = Guid.NewGuid(),
            PromotionId = promotionId,
            TargetType = t.TargetType,
            TargetId = t.TargetType == PromotionTargetType.All ? null : t.TargetId,
        });
}
