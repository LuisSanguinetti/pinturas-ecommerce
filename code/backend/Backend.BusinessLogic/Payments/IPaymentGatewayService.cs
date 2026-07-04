using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Payments;

public record PaymentInitiationResult(string Provider, string ProviderReference);

// Hosted-checkout only (CLAUDE.md obligation #2) — this seam never sees raw card data.
public interface IPaymentGatewayService
{
    Task<PaymentInitiationResult> InitiatePaymentAsync(Order order);
}
