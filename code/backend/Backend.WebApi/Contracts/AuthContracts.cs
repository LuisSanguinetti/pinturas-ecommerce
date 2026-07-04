using System.ComponentModel.DataAnnotations;

namespace Backend.WebApi.Contracts;

public record RegisterRequest(
    [property: Required, EmailAddress] string Email,
    [property: Required, MinLength(8)] string Password,
    [property: Required] string FullName);

public record LoginRequest(
    [property: Required, EmailAddress] string Email,
    [property: Required] string Password);

public record AuthResponse(Guid SessionToken, Guid CustomerId, string Email, string FullName);
