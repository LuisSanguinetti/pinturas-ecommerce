using Backend.DataAccess.Context;
using Microsoft.AspNetCore.Mvc;

namespace Backend.WebApi.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController(AppDbContext dbContext) : ControllerBase
{
    // Liveness + DB connectivity check for the platform (Render) and monitoring.
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var dbReachable = await dbContext.Database.CanConnectAsync();
        var status = dbReachable ? "healthy" : "degraded";
        var payload = new { status, database = dbReachable ? "up" : "down" };

        return dbReachable ? Ok(payload) : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }
}
