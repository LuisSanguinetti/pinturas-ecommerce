namespace Backend.BusinessLogic.Sessions;

public interface ISessionService
{
    Task<Guid> CreateSessionAsync(Guid customerId);
    Task<Guid?> GetCustomerIdAsync(Guid token);
    Task InvalidateAsync(Guid token);

    // Deletes all expired session rows. Returns how many were removed.
    Task<int> PurgeExpiredAsync();
}
