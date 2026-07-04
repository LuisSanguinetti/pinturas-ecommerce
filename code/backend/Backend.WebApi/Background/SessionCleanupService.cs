using Backend.BusinessLogic.Sessions;

namespace Backend.WebApi.Background;

// Periodically deletes expired sessions so the table doesn't grow unbounded.
// Resolves the scoped ISessionService inside a fresh scope each run.
public class SessionCleanupService(IServiceProvider services, ILogger<SessionCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                using var scope = services.CreateScope();
                var sessionService = scope.ServiceProvider.GetRequiredService<ISessionService>();
                var removed = await sessionService.PurgeExpiredAsync();
                if (removed > 0)
                {
                    logger.LogInformation("Purged {Count} expired session(s).", removed);
                }
            }
            catch (Exception ex)
            {
                // Never let a transient failure kill the loop.
                logger.LogError(ex, "Session cleanup run failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
