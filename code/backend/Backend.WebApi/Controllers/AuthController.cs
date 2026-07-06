using Backend.BusinessLogic.Auth;
using Backend.WebApi.Contracts;
using Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Backend.WebApi.Controllers;

// Rate-limited tightly ("auth" policy) — login/register are the brute-force and
// bot-signup surface, and the same login is used by store admins.
[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var result = await authService.RegisterAsync(request.Email, request.Password, request.FullName);
        return Ok(ToResponse(result));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var result = await authService.LoginAsync(request.Email, request.Password);
        return Ok(ToResponse(result));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromHeader(Name = "X-Session-Token")] Guid sessionToken)
    {
        await authService.LogoutAsync(sessionToken);
        return NoContent();
    }

    // Lets the seed admin (and any customer) rotate their password in-app.
    [HttpPost("change-password")]
    [AuthorizeSession]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var customerId = (Guid)HttpContext.Items[SessionAuthFilter.CustomerIdItemKey]!;
        await authService.ChangePasswordAsync(customerId, request.CurrentPassword, request.NewPassword);
        return NoContent();
    }

    private static AuthResponse ToResponse(AuthResult result)
        => new(result.SessionToken, result.Customer.Id, result.Customer.Email, result.Customer.FullName);
}
