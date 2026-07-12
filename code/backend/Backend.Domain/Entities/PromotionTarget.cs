using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

// One targeting rule for a promotion. A promotion can have several (e.g. two
// categories). TargetId is the Section/Category/Brand/Product id; null for All.
public class PromotionTarget
{
    public Guid Id { get; set; }
    public Guid PromotionId { get; set; }
    public PromotionTargetType TargetType { get; set; }
    public Guid? TargetId { get; set; }

    public Promotion Promotion { get; set; } = null!;
}
