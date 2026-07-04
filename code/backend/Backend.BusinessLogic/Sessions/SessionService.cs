using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Sessions;

// GUID token-based auth pattern carried over from prior work (DarkKitchen):
// the bearer token IS the Session row's Id, looked up by the WebApi auth filter.
public class SessionService(IRepository<Session> sessions) : ISessionService
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(12);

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

    public async Task<int> PurgeExpiredAsync()
    {
        var now = DateTime.UtcNow;
        var expired = await sessions.FindAsync(s => s.ExpiresAt < now);
        foreach (var session in expired)
        {
            sessions.Remove(session);
        }

        if (expired.Count > 0)
        {
            await sessions.SaveChangesAsync();
        }

        return expired.Count;
    }
}
