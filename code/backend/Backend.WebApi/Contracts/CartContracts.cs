using System.ComponentModel.DataAnnotations;

namespace Backend.WebApi.Contracts;

public record AddCartItemRequest(Guid VariantId, [property: Range(1, int.MaxValue)] int Quantity);

public record UpdateCartItemRequest([property: Range(1, int.MaxValue)] int Quantity);

public record CartItemResponse(Guid Id, Guid VariantId, int Quantity);

public record CartResponse(Guid Id, Guid CartToken, IReadOnlyList<CartItemResponse> Items);
