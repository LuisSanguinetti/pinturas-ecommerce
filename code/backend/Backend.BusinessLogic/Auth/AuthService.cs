using Backend.BusinessLogic.Sessions;
using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Auth;

public class AuthService(
    IRepository<Customer> customers,
    IPasswordHasherService passwordHasher,
    ISessionService sessionService) : IAuthService
{
    public async Task<AuthResult> RegisterAsync(string email, string password, string fullName)
    {
        var existing = await customers.FindAsync(c => c.Email == email);
        if (existing.Count > 0)
        {
            throw new InvalidOperationException($"A customer with email '{email}' already exists.");
        }

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            Email = email,
            FullName = fullName,
            PasswordHash = string.Empty,
        };
        customer.PasswordHash = passwordHasher.Hash(customer, password);

        await customers.AddAsync(customer);
        await customers.SaveChangesAsync();

        var token = await sessionService.CreateSessionAsync(customer.Id);
        return new AuthResult(token, customer);
    }

    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        var matches = await customers.FindAsync(c => c.Email == email);
        var customer = matches.FirstOrDefault();
        if (customer is null || !passwordHasher.Verify(customer, password))
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        var token = await sessionService.CreateSessionAsync(customer.Id);
        return new AuthResult(token, customer);
    }

    public Task LogoutAsync(Guid sessionToken) => sessionService.InvalidateAsync(sessionToken);
}
