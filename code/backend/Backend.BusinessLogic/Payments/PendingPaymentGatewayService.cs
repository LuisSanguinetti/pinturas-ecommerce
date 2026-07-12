using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Payments;

// Placeholder implementation — no Mercado Pago/dLocal account or API credentials
// exist yet. This intentionally does NOT call any real payment API; it just
// marks the payment as pending so checkout can be exercised end-to-end.
// Replace with a real Checkout Pro / Payment Brick integration once credentials
// are available. Never hand-roll card handling here (PCI) — only ever redirect to
// the provider's hosted checkout.
public class PendingPaymentGatewayService : IPaymentGatewayService
{
    public Task<PaymentInitiationResult> InitiatePaymentAsync(Order order)
        // No CheckoutUrl yet — the storefront shows "payment pending" instead of redirecting.
        => Task.FromResult(new PaymentInitiationResult("MercadoPago", $"pending-{order.Id}", CheckoutUrl: null));

    public Task<PaymentWebhookEvent?> ParseWebhookAsync(string body, IReadOnlyDictionary<string, string> headers)
        // Surfaced as 501 by the webhook endpoint until a real provider is configured.
        => throw new NotSupportedException("No payment provider is configured yet.");
}
