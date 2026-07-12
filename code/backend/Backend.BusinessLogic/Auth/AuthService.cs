using Backend.BusinessLogic.Sessions;
using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;
using Microsoft.AspNetCore.Identity;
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

    // A valid PBKDF2 hash of a throwaway password, verified when the email doesn't
    // exist so login costs ~the same whether or not the account is real — closes the
    // timing side-channel that would otherwise reveal which emails are registered.
    private static readonly string DummyHash = new PasswordHasher<Customer>().HashPassword(
        new Customer { Email = string.Empty, PasswordHash = string.Empty, FullName = string.Empty },
        "not-a-real-password");

    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        email = NormalizeEmail(email);
        var matches = await customers.FindAsync(c => c.Email == email);
        var customer = matches.FirstOrDefault();

        if (customer is null)
        {
            // Spend equivalent work verifying a dummy hash, then fail identically.
            passwordHasher.Verify(
                new Customer { Email = email, PasswordHash = DummyHash, FullName = string.Empty }, password);
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        if (!passwordHasher.Verify(customer, password))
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
