using Backend.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Backend.BusinessLogic.Auth;

// Wraps ASP.NET Core Identity's PasswordHasher (PBKDF2) so no auth crypto is
// hand-rolled anywhere else in the codebase. Always use a vetted hasher.
public class PasswordHasherService : IPasswordHasherService
{
    private readonly PasswordHasher<Customer> _hasher = new();

    public string Hash(Customer customer, string plainTextPassword)
        => _hasher.HashPassword(customer, plainTextPassword);

    public bool Verify(Customer customer, string plainTextPassword)
        => _hasher.VerifyHashedPassword(customer, customer.PasswordHash, plainTextPassword)
            != PasswordVerificationResult.Failed;
}
