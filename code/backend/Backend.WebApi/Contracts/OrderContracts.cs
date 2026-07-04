using Backend.Domain.Enums;

namespace Backend.WebApi.Contracts;

public record CheckoutRequest(Guid CartId);

public record ConfirmPaymentRequest(bool Approved);

public record UpdateOrderStatusRequest(OrderStatus Status);

public record OrderItemResponse(Guid Id, Guid VariantId, int Quantity, decimal UnitPriceAtPurchase);

public record OrderResponse(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    decimal Subtotal,
    decimal Discount,
    decimal TaxTotal,
    decimal Total,
    DateTime PlacedAt);
