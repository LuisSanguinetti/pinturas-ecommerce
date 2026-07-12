using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Payments;

// CheckoutUrl is the provider's hosted-checkout redirect (Mercado Pago Checkout
// Pro `init_point` / dLocal redirect URL). Null while no real provider is wired.
public record PaymentInitiationResult(string Provider, string ProviderReference, string? CheckoutUrl);

// A provider callback that changes an order's payment state. Null OrderId events
// are ignored by the webhook endpoint.
public record PaymentWebhookEvent(Guid OrderId, bool Approved);

// Hosted-checkout only (PCI) — this seam never sees raw card data.
public interface IPaymentGatewayService
{
    Task<PaymentInitiationResult> InitiatePaymentAsync(Order order);

    // Parses AND verifies (signature!) a provider webhook callback. Returns null
    // for events that don't affect any order. Implementations must be safe to call
    // with hostile input — this is a public, unauthenticated endpoint.
    Task<PaymentWebhookEvent?> ParseWebhookAsync(string body, IReadOnlyDictionary<string, string> headers);
}
