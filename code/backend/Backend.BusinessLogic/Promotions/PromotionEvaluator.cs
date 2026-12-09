using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.BusinessLogic.Promotions;

// Result of evaluating a product's price against active promotions.
public sealed record PromotionMatch(decimal DiscountAmount, decimal DiscountedPrice, string PromotionName);

// Resolves how currently-active promotions apply to a product/line. Built once per
// request from the active promotions + category hierarchy (see BuildEvaluatorAsync),
// then reused across many products cheaply (no per-product DB calls).
//
// Rule (see design/adr/0004-promotion-targeting.md):
//   - A promotion applies to a product if ANY of its targets match (empty targets =
//     store-wide). A Category target also matches the category's descendants.
//   - Per item, only the single best NON-stackable promotion applies; STACKABLE ones
//     add on top. Total discount is capped at the line's net (never negative price).
//   - Percentage = % of the line; Fixed = amount off each unit.
public sealed class PromotionEvaluator
{
    private readonly List<(Promotion Promotion, List<PromotionTarget> Targets)> _promotions;
    private readonly Dictionary<Guid, Guid?> _categoryParent;

    // Hard ceiling on total discount as a fraction of the line net (from config).
    // Defense-in-depth so stacked promotions can never bring an item below this floor
    // (e.g. 1.0 = up to free; 0.6 = at most 60% off). Belt to the always-on 0..net clamp.
    private readonly decimal _maxDiscountFraction;

    internal PromotionEvaluator(
        IReadOnlyList<Promotion> active,
        IReadOnlyList<PromotionTarget> targets,
        Dictionary<Guid, Guid?> categoryParent,
        decimal maxDiscountFraction = 1m)
    {
        var byPromotion = targets
            .GroupBy(t => t.PromotionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        _promotions = active
            .Select(p => (p, byPromotion.TryGetValue(p.Id, out var t) ? t : new List<PromotionTarget>()))
            .ToList();
        _categoryParent = categoryParent;
        _maxDiscountFraction = Math.Clamp(maxDiscountFraction, 0m, 1m);
    }

    // Total discount for a line, given its net (unit * qty). Best non-stackable + all stackable.
    // `quantity` is the number of units in the line: a Fixed promotion is an amount off
    // EACH unit, so the listed "ahora" price, the cart and the order always agree, and
    // splitting a purchase across orders gains nothing.
    public decimal LineDiscount(
        Guid? sectionId, Guid? categoryId, Guid? brandId, Guid productId, decimal lineNet, int quantity = 1)
    {
        if (lineNet <= 0 || quantity <= 0)
        {
            return 0m;
        }

        var chain = CategoryChain(categoryId);
        decimal bestNonStackable = 0m;
        decimal stackableSum = 0m;

        foreach (var (promotion, promoTargets) in _promotions)
        {
            if (!Applies(promoTargets, sectionId, brandId, productId, chain))
            {
                continue;
            }

            var amount = DiscountAmount(promotion, lineNet, quantity);
            if (promotion.Stackable)
            {
                stackableSum += amount;
            }
            else if (amount > bestNonStackable)
            {
                bestNonStackable = amount;
            }
        }

        return Math.Clamp(bestNonStackable + stackableSum, 0m, lineNet * _maxDiscountFraction);
    }

    // For a listing badge: the total discount + discounted price, named after the
    // single biggest contributing promotion. Null when nothing applies.
    public PromotionMatch? Evaluate(Guid? sectionId, Guid? categoryId, Guid? brandId, Guid productId, decimal netPrice)
    {
        var discount = LineDiscount(sectionId, categoryId, brandId, productId, netPrice);
        if (discount <= 0)
        {
            return null;
        }

        var chain = CategoryChain(categoryId);
        string? topName = null;
        decimal topAmount = 0m;
        foreach (var (promotion, promoTargets) in _promotions)
        {
            if (!Applies(promoTargets, sectionId, brandId, productId, chain))
            {
                continue;
            }

            var amount = DiscountAmount(promotion, netPrice, 1);
            if (amount > topAmount)
            {
                topAmount = amount;
                topName = promotion.Name;
            }
        }

        return new PromotionMatch(
            decimal.Round(discount, 2),
            decimal.Round(netPrice - discount, 2),
            topName ?? "Promoción");
    }

    private bool Applies(
        List<PromotionTarget> targets, Guid? sectionId, Guid? brandId, Guid productId, HashSet<Guid> categoryChain)
    {
        if (targets.Count == 0)
        {
            return true; // store-wide
        }

        foreach (var target in targets)
        {
            var matched = target.TargetType switch
            {
                PromotionTargetType.All => true,
                PromotionTargetType.Section => target.TargetId == sectionId,
                PromotionTargetType.Brand => target.TargetId == brandId,
                PromotionTargetType.Product => target.TargetId == productId,
                PromotionTargetType.Category => target.TargetId is Guid id && categoryChain.Contains(id),
                _ => false,
            };
            if (matched)
            {
                return true;
            }
        }

        return false;
    }

    // The category and all its ancestors, so a "Látex" target also hits "Látex Interior".
    private HashSet<Guid> CategoryChain(Guid? categoryId)
    {
        var chain = new HashSet<Guid>();
        var current = categoryId;
        while (current is Guid id && chain.Add(id))
        {
            current = _categoryParent.GetValueOrDefault(id);
        }
        return chain;
    }

    // A negative Value can never turn into a surcharge or eat into other discounts.
    private static decimal DiscountAmount(Promotion promotion, decimal net, int quantity)
    {
        var value = Math.Max(0m, promotion.Value);
        return promotion.DiscountType == DiscountType.Percentage
            ? net * (Math.Min(value, 100m) / 100m)
            : Math.Min(value * quantity, net); // Fixed: amount off each unit, capped at the line net
    }
}
