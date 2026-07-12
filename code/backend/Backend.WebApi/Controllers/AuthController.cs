using Backend.BusinessLogic.Auth;
using Backend.WebApi.Auth;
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
public class AuthController(
    IAuthService authService,
    IWebHostEnvironment environment,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var result = await authService.RegisterAsync(request.Email, request.Password, request.FullName);
        SetSessionCookie(result.SessionToken);
        return Ok(ToResponse(result));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var result = await authService.LoginAsync(request.Email, request.Password);
        SetSessionCookie(result.SessionToken);
        return Ok(ToResponse(result));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromHeader(Name = "X-Session-Token")] Guid? sessionToken)
    {
        var token = sessionToken ?? ReadSessionCookie();
        if (token is not null)
        {
            await authService.LogoutAsync(token.Value);
        }

        Response.Cookies.Delete(SessionCookie.Name, SessionCookie.Options(environment, configuration));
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

    private void SetSessionCookie(Guid token)
        => Response.Cookies.Append(SessionCookie.Name, token.ToString(), SessionCookie.Options(environment, configuration));

    private Guid? ReadSessionCookie()
        => Request.Cookies.TryGetValue(SessionCookie.Name, out var raw) && Guid.TryParse(raw, out var token)
            ? token
            : null;
}
