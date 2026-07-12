using Backend.BusinessLogic.Sessions;
using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.WebApi.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Backend.WebApi.Filters;

// GUID token-based auth filter carried over from prior work (DarkKitchen).
// Reads the bearer token, resolves it to a Customer via ISessionService, and
// stashes the CustomerId on HttpContext.Items for controllers to read.
public class SessionAuthFilter(ISessionService sessionService) : IAsyncAuthorizationFilter
{
    public const string CustomerIdItemKey = "CustomerId";
    public const string ActorEmailItemKey = "ActorEmail";

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (!TryReadSessionToken(context.HttpContext.Request, out var token))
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

    internal static bool TryReadSessionToken(HttpRequest request, out Guid token)
    {
        if (request.Headers.TryGetValue("X-Session-Token", out var tokenHeader)
            && Guid.TryParse(tokenHeader, out token))
        {
            return true;
        }

        if (request.Cookies.TryGetValue(SessionCookie.Name, out var cookie)
            && Guid.TryParse(cookie, out token))
        {
            return true;
        }

        token = Guid.Empty;
        return false;
    }
}

// Usage: [ServiceFilter(typeof(SessionAuthFilter))] on controllers/actions that require auth.
public class AuthorizeSessionAttribute() : ServiceFilterAttribute(typeof(SessionAuthFilter));

// Same token validation as SessionAuthFilter, plus a CustomerRole.Admin check —
// used to gate the admin-only CRUD endpoints (catalog, promotions, order management).
public class AdminAuthFilter(ISessionService sessionService, IRepository<Customer> customers) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (!SessionAuthFilter.TryReadSessionToken(context.HttpContext.Request, out var token))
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

        var customer = await customers.GetByIdAsync(customerId.Value);
        if (customer is null || customer.Role != CustomerRole.Admin)
        {
            context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
            return;
        }

        context.HttpContext.Items[SessionAuthFilter.CustomerIdItemKey] = customerId.Value;
        // Stashed so the audit filter can attribute the action to this admin.
        context.HttpContext.Items[SessionAuthFilter.ActorEmailItemKey] = customer.Email;
    }
}

// Usage: [ServiceFilter(typeof(AdminAuthFilter))] on controllers/actions restricted to admins.
public class AuthorizeAdminAttribute() : ServiceFilterAttribute(typeof(AdminAuthFilter));
