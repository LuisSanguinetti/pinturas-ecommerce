using Backend.BusinessLogic.Sessions;
using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Backend.BusinessLogic.Auth;

public class AuthService(
    IRepository<Customer> customers,
    IPasswordHasherService passwordHasher,
    ISessionService sessionService) : IAuthService
{
    // Emails are stored/compared lowercased so "User@x.com" and "user@x.com" are
    // the same account (Postgres string comparison is case-sensitive).
    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public async Task<AuthResult> RegisterAsync(string email, string password, string fullName)
    {
        email = NormalizeEmail(email);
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
        try
        {
            await customers.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" })
        {
            // Concurrent register raced past the pre-check; same 409 as the normal path.
            throw new InvalidOperationException($"A customer with email '{email}' already exists.");
        }

        var token = await sessionService.CreateSessionAsync(customer.Id);
        return new AuthResult(token, customer);
    }

    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        email = NormalizeEmail(email);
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

    public async Task ChangePasswordAsync(Guid customerId, string currentPassword, string newPassword)
    {
        var customer = await customers.GetByIdAsync(customerId)
            ?? throw new KeyNotFoundException("Customer not found.");

        if (!passwordHasher.Verify(customer, currentPassword))
        {
            throw new UnauthorizedAccessException("Current password is incorrect.");
        }

        customer.PasswordHash = passwordHasher.Hash(customer, newPassword);
        customers.Update(customer);
        await customers.SaveChangesAsync();

        // Standard practice: a password change revokes every existing session, so a
        // stolen token stops working. The caller simply logs in again.
        await sessionService.RevokeAllForCustomerAsync(customerId);
    }
}
