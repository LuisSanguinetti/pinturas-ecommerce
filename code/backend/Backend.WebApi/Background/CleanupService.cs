using Backend.BusinessLogic.Carts;
using Backend.BusinessLogic.Orders;
using Backend.BusinessLogic.Sessions;

namespace Backend.WebApi.Background;

// Hourly maintenance: purges expired sessions, deletes stale anonymous carts,
// and cancels orders stuck in PaymentPending (releasing their stock) so
// abandoned checkouts can't lock inventory forever.
public class CleanupService(IServiceProvider services, IConfiguration config, ILogger<CleanupService> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var cartRetention = TimeSpan.FromDays(config.GetValue("Cleanup:AnonymousCartRetentionDays", 30));
        var orderExpiry = TimeSpan.FromHours(config.GetValue("Cleanup:PaymentPendingExpiryHours", 24));

        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                using var scope = services.CreateScope();

                var sessions = await scope.ServiceProvider.GetRequiredService<ISessionService>().PurgeExpiredAsync();
                var carts = await scope.ServiceProvider.GetRequiredService<ICartService>()
                    .PurgeStaleAnonymousCartsAsync(cartRetention);
                var orders = await scope.ServiceProvider.GetRequiredService<IOrderService>()
                    .CancelStalePaymentPendingAsync(orderExpiry);

                if (sessions + carts + orders > 0)
                {
                    logger.LogInformation(
                        "Cleanup: {Sessions} session(s), {Carts} anonymous cart(s), {Orders} stale order(s).",
                        sessions, carts, orders);
                }
            }
            catch (Exception ex)
            {
                // Never let a transient failure kill the loop.
                logger.LogError(ex, "Cleanup run failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
