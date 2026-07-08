namespace Backend.Domain.Enums;

// What a promotion applies to. A promotion with NO targets is store-wide (same as All).
// Category targets also match the category's descendants (see PromotionEvaluator).
public enum PromotionTargetType
{
    All = 0,
    Section = 1,
    Category = 2,
    Brand = 3,
    Product = 4,
}
