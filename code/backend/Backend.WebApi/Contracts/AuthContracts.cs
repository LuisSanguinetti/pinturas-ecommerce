using System.ComponentModel.DataAnnotations;

namespace Backend.WebApi.Contracts;

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string Password,
    [Required] string FullName);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, MinLength(8)] string NewPassword);

public record AuthResponse(Guid SessionToken, Guid CustomerId, string Email, string FullName);
