using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Auth;

public record AuthResult(Guid SessionToken, Customer Customer);

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(string email, string password, string fullName);
    Task<AuthResult> LoginAsync(string email, string password);
    Task LogoutAsync(Guid sessionToken);
    Task ChangePasswordAsync(Guid customerId, string currentPassword, string newPassword);
}
