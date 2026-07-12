using System.ComponentModel.DataAnnotations;
using Backend.Domain.Enums;

namespace Backend.WebApi.Contracts;

public record PromotionRequest(
    [Required] string Name,
    DiscountType DiscountType,
    [Range(0, double.MaxValue)] decimal Value,
    DateTime StartsAt,
    DateTime EndsAt,
    bool Stackable,
    IReadOnlyList<PromotionTargetRequest> Targets);

public record PromotionTargetRequest(
    PromotionTargetType TargetType,
    Guid? TargetId);

public record PromotionResponse(
    Guid Id,
    string Name,
    DiscountType DiscountType,
    decimal Value,
    DateTime StartsAt,
    DateTime EndsAt,
    bool Stackable,
    IReadOnlyList<PromotionTargetResponse> Targets);

public record PromotionTargetResponse(
    PromotionTargetType TargetType,
    Guid? TargetId);
