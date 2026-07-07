using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Sessions;

// GUID token-based auth pattern carried over from prior work (DarkKitchen):
// the bearer token IS the Session row's Id, looked up by the WebApi auth filter.
public class SessionService(IRepository<Session> sessions) : ISessionService
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(12);

    // Cap concurrent sessions per customer: prevents unbounded row growth from
    // repeated logins (or a leaked credential being farmed).
    private const int MaxSessionsPerCustomer = 10;

    public async Task<Guid> CreateSessionAsync(Guid customerId)
    {
        var now = DateTime.UtcNow;
        var session = new Session
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            CreatedAt = now,
            ExpiresAt = now.Add(SessionLifetime),
        };

        await sessions.AddAsync(session);

        // Evict oldest sessions beyond the cap (the new one counts toward it).
        var existing = await sessions.FindAsync(s => s.CustomerId == customerId);
        foreach (var old in existing.OrderBy(s => s.CreatedAt).Take(Math.Max(0, existing.Count + 1 - MaxSessionsPerCustomer)))
        {
            sessions.Remove(old);
        }

        await sessions.SaveChangesAsync();

        return session.Id;
    }

    public async Task<Guid?> GetCustomerIdAsync(Guid token)
    {
        var session = await sessions.GetByIdAsync(token);
        if (session is null || session.ExpiresAt < DateTime.UtcNow)
        {
            return null;
        }

        return session.CustomerId;
    }

    public async Task InvalidateAsync(Guid token)
    {
        var session = await sessions.GetByIdAsync(token);
        if (session is null)
        {
            return;
        }

        sessions.Remove(session);
        await sessions.SaveChangesAsync();
    }

    public async Task RevokeAllForCustomerAsync(Guid customerId)
    {
        await sessions.DeleteWhereAsync(s => s.CustomerId == customerId);
    }

    public async Task<int> PurgeExpiredAsync()
    {
        var now = DateTime.UtcNow;
        return await sessions.DeleteWhereAsync(s => s.ExpiresAt < now);
    }
}
