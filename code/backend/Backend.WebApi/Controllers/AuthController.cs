using Backend.BusinessLogic.Auth;
using Backend.WebApi.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Backend.WebApi.Controllers;

[ApiController]
[Route("api/auth")]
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

    private static AuthResponse ToResponse(AuthResult result)
        => new(result.SessionToken, result.Customer.Id, result.Customer.Email, result.Customer.FullName);
}
