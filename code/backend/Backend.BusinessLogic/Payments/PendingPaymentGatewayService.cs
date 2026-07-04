using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Payments;

// Placeholder implementation — no Mercado Pago/dLocal account or API credentials
// exist yet. This intentionally does NOT call any real payment API; it just
// marks the payment as pending so checkout can be exercised end-to-end.
// Replace with a real Checkout Pro / Payment Brick integration once credentials
// are available. Never hand-roll card handling here (CLAUDE.md obligation #2) —
// only ever redirect to the provider's hosted checkout.
public class PendingPaymentGatewayService : IPaymentGatewayService
{
    public Task<PaymentInitiationResult> InitiatePaymentAsync(Order order)
        => Task.FromResult(new PaymentInitiationResult("MercadoPago", $"pending-{order.Id}"));
}
