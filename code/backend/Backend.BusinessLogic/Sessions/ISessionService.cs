namespace Backend.BusinessLogic.Sessions;

public interface ISessionService
{
    Task<Guid> CreateSessionAsync(Guid customerId);
    Task<Guid?> GetCustomerIdAsync(Guid token);
    Task InvalidateAsync(Guid token);
}
