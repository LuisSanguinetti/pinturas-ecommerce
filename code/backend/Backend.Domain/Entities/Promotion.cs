using System.ComponentModel.DataAnnotations;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Promotion
{
    public Guid Id { get; set; }
    [MaxLength(200)]
    public required string Name { get; set; }
    public DiscountType DiscountType { get; set; }
    public decimal Value { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }

    // When true this promotion adds on top of others on the same item. When false
    // (default) only the single best non-stackable promotion applies per item.
    public bool Stackable { get; set; }

    // Targeting rules. EMPTY = store-wide (applies to every product). See
    // PromotionTargetType and PromotionEvaluator for how matches are resolved.
    public ICollection<PromotionTarget> Targets { get; set; } = new List<PromotionTarget>();
}
