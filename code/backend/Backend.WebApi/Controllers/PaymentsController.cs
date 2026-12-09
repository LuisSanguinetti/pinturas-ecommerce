using Backend.BusinessLogic.Orders;
using Backend.BusinessLogic.Payments;
using Microsoft.AspNetCore.Mvc;

namespace Backend.WebApi.Controllers;

// Public, unauthenticated provider callback (Mercado Pago / dLocal notify here).
// The gateway implementation is responsible for signature verification; this
// endpoint is idempotent — replayed events for already-processed orders are
// acknowledged without changing anything, so provider retries are safe.
[ApiController]
[Route("api/payments")]
public class PaymentsController(
    IPaymentGatewayService paymentGateway,
    IOrderService orderService,
    ILogger<PaymentsController> logger) : ControllerBase
{
    [HttpPost("webhook")]
    public async Task<IActionResult> Webhook()
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();
        var headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString());

        PaymentWebhookEvent? webhookEvent;
        try
        {
            webhookEvent = await paymentGateway.ParseWebhookAsync(body, headers);
        }
        catch (NotSupportedException)
        {
            return StatusCode(StatusCodes.Status501NotImplemented, "No payment provider is configured.");
        }

        if (webhookEvent is null)
        {
            return Ok(); // irrelevant event — acknowledge so the provider stops retrying
        }

        try
        {
            await orderService.ConfirmPaymentAsync(webhookEvent.OrderId, webhookEvent.Approved, webhookEvent.Amount);
        }
        catch (PaymentAmountMismatchException ex)
        {
            // Paid amount != order total: do NOT mark the order paid. Acknowledge (a retry
            // would carry the same amount) and leave it for a human to resolve.
            logger.LogCritical(
                "Payment amount mismatch on order {OrderId}: expected {Expected}, provider reported {Reported}. Order left unpaid.",
                ex.OrderId, ex.Expected, ex.Reported);
        }
        catch (InvalidOperationException)
        {
            // Order already left PaymentPending (duplicate/replayed notification) — idempotent ack.
            logger.LogInformation("Webhook replay for order {OrderId} ignored.", webhookEvent.OrderId);
        }
        catch (KeyNotFoundException)
        {
            logger.LogWarning("Webhook referenced unknown order {OrderId}.", webhookEvent.OrderId);
        }

        return Ok();
    }
}
