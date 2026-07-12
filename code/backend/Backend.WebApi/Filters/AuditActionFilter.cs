using Backend.BusinessLogic.Auditing;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Backend.WebApi.Filters;

// Records an audit entry for admin write actions. Registered globally, but only
// writes when the request is an admin-authenticated mutation (POST/PUT/DELETE with
// an actor email stashed by AdminAuthFilter) that succeeded (2xx). Reads/logins and
// non-admin requests are ignored. Only action metadata is stored — never bodies,
// tokens or passwords.
public class AuditActionFilter(IAuditService auditService) : IAsyncActionFilter
{
    private static readonly HashSet<string> MutatingMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "POST", "PUT", "PATCH", "DELETE",
    };

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();

        var http = executed.HttpContext;
        var method = http.Request.Method;

        if (!MutatingMethods.Contains(method))
        {
            return;
        }

        if (http.Items[SessionAuthFilter.ActorEmailItemKey] is not string actorEmail)
        {
            return; // not an admin-authenticated action
        }

        var status = http.Response.StatusCode;
        if (status is < 200 or >= 300)
        {
            return; // only record successful mutations
        }

        var actorId = http.Items[SessionAuthFilter.CustomerIdItemKey] as Guid?;
        var actorIp = http.Connection.RemoteIpAddress?.ToString();
        await auditService.RecordAsync(
            actorId, actorEmail, method, http.Request.Path, status, actorIp, http.TraceIdentifier);
    }
}
