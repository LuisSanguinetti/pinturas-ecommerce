using System.ComponentModel.DataAnnotations;

namespace Backend.WebApi.Contracts;

// Upper bound mirrors CartService.MaxQuantityPerLine (the service enforces it too).
public record AddCartItemRequest(Guid VariantId, [Range(1, 999)] int Quantity);

public record UpdateCartItemRequest([Range(1, 999)] int Quantity);

public record CartItemResponse(
    Guid Id,
    Guid VariantId,
    Guid ProductId,
    string ProductName,
    string VariantLabel,
    decimal UnitPrice,
    int Quantity,
    string? ImageUrl,
    // Active-promotion discount for this line; paid = UnitPrice*Quantity - LineDiscount.
    decimal LineDiscount);

public record CartResponse(Guid Id, Guid CartToken, IReadOnlyList<CartItemResponse> Items);
