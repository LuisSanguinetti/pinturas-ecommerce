using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.BusinessLogic.Promotions;

public interface IPromotionService
{
    Task<IReadOnlyList<Promotion>> ListActiveAsync();
    Task<IReadOnlyList<Promotion>> ListAllAsync();
    Task<Promotion> GetByIdAsync(Guid id);
    Task<Promotion> CreateAsync(string name, DiscountType discountType, decimal value, DateTime startsAt, DateTime endsAt);
    Task<Promotion> UpdateAsync(Guid id, string name, DiscountType discountType, decimal value, DateTime startsAt, DateTime endsAt);
    Task DeleteAsync(Guid id);

    // Returns the largest discount any single currently-active, store-wide promotion
    // would apply to the given net subtotal. Promotions do not stack — the best one
    // wins. Never exceeds the subtotal. Returns 0 when nothing is active.
    Task<decimal> CalculateBestDiscountAsync(decimal subtotal);
}
