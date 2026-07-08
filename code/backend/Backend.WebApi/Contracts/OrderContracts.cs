using System.ComponentModel.DataAnnotations;
using Backend.Domain.Enums;

namespace Backend.WebApi.Contracts;

public record CheckoutRequest(
    Guid CartId,
    DeliveryMethod DeliveryMethod,
    [Required, StringLength(50)] string ContactPhone,
    [StringLength(500)] string? ShippingAddress,
    [StringLength(100)] string? ShippingCity,
    [StringLength(1000)] string? Notes);

public record ConfirmPaymentRequest(bool Approved);

public record UpdateOrderStatusRequest(OrderStatus Status);

public record OrderItemResponse(
    Guid Id, Guid VariantId, int Quantity, decimal UnitPriceAtPurchase, decimal LineDiscount);

public record OrderResponse(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    decimal Subtotal,
    decimal Discount,
    decimal TaxTotal,
    decimal Total,
    DateTime PlacedAt,
    DeliveryMethod DeliveryMethod,
    string? ContactPhone,
    string? ShippingAddress,
    string? ShippingCity,
    string? Notes)
{
    // Hosted-checkout redirect for the shopper; only set on the checkout response,
    // and null until a real payment provider is configured.
    public string? PaymentUrl { get; init; }
}
