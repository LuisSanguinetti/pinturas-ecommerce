using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.BusinessLogic.Promotions;

public sealed record PromotionTargetInput(PromotionTargetType TargetType, Guid? TargetId);

public interface IPromotionService
{
    Task<IReadOnlyList<Promotion>> ListActiveAsync();
    Task<IReadOnlyList<Promotion>> ListAllAsync();
    Task<Promotion> GetByIdAsync(Guid id);
    Task<Promotion> CreateAsync(
        string name,
        DiscountType discountType,
        decimal value,
        DateTime startsAt,
        DateTime endsAt,
        bool stackable,
        IReadOnlyList<PromotionTargetInput> targets);
    Task<Promotion> UpdateAsync(
        Guid id,
        string name,
        DiscountType discountType,
        decimal value,
        DateTime startsAt,
        DateTime endsAt,
        bool stackable,
        IReadOnlyList<PromotionTargetInput> targets);
    Task DeleteAsync(Guid id);

    // Builds a per-request evaluator that resolves targeted promotions per product/line
    // (category/brand/section/product, best-per-item + stackable). Used by checkout and listings.
    Task<PromotionEvaluator> BuildEvaluatorAsync();

    // Legacy store-wide, subtotal-level "best single discount". Superseded by the
    // evaluator for line-level targeting; kept for the simple store-wide case.
    Task<decimal> CalculateBestDiscountAsync(decimal subtotal);
}
