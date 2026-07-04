using System.ComponentModel.DataAnnotations;
using Backend.Domain.Enums;

namespace Backend.WebApi.Contracts;

public record PromotionRequest(
    [property: Required] string Name,
    DiscountType DiscountType,
    [property: Range(0, double.MaxValue)] decimal Value,
    DateTime StartsAt,
    DateTime EndsAt);

public record PromotionResponse(
    Guid Id,
    string Name,
    DiscountType DiscountType,
    decimal Value,
    DateTime StartsAt,
    DateTime EndsAt);
