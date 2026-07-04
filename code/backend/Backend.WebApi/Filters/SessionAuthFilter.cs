using Backend.BusinessLogic.Sessions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Backend.WebApi.Filters;

// GUID token-based auth filter carried over from prior work (DarkKitchen).
// Reads the bearer token, resolves it to a Customer via ISessionService, and
// stashes the CustomerId on HttpContext.Items for controllers to read.
public class SessionAuthFilter(ISessionService sessionService) : IAsyncAuthorizationFilter
{
    public const string CustomerIdItemKey = "CustomerId";

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (!context.HttpContext.Request.Headers.TryGetValue("X-Session-Token", out var tokenHeader)
            || !Guid.TryParse(tokenHeader, out var token))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var customerId = await sessionService.GetCustomerIdAsync(token);
        if (customerId is null)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        context.HttpContext.Items[CustomerIdItemKey] = customerId.Value;
    }
}

// Usage: [ServiceFilter(typeof(SessionAuthFilter))] on controllers/actions that require auth.
public class AuthorizeSessionAttribute() : ServiceFilterAttribute(typeof(SessionAuthFilter));
