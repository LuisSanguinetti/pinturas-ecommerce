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
}
