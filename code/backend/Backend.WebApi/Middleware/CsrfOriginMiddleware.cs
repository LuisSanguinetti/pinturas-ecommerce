using Backend.WebApi.Auth;

namespace Backend.WebApi.Middleware;

// CSRF defense for the httpOnly session cookie. Because the cookie is SameSite=None
// in production (cross-site storefront/admin), the browser attaches it on cross-site
// requests — so a malicious page could forge state-changing calls. This blocks any
// unsafe (POST/PUT/PATCH/DELETE) request that carries the session cookie unless its
// Origin/Referer is one of the configured allowed origins (same list as CORS).
//
// Not affected: requests authenticated by the X-Session-Token header (an attacker
// cannot set custom headers cross-site), the payment webhook (no cookie), and login/
// register (no cookie yet). Non-browser clients that send neither header pass through.
public class CsrfOriginMiddleware(RequestDelegate next, IConfiguration configuration)
{
    private static readonly HashSet<string> UnsafeMethods =
        new(StringComparer.OrdinalIgnoreCase) { "POST", "PUT", "PATCH", "DELETE" };

    private readonly HashSet<string> _allowedOrigins =
        new(configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [], StringComparer.OrdinalIgnoreCase);

    public async Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;

        if (UnsafeMethods.Contains(request.Method) && request.Cookies.ContainsKey(SessionCookie.Name))
        {
            var origin = OriginOf(request);
            if (origin is not null && !_allowedOrigins.Contains(origin))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync("Cross-site request blocked.");
                return;
            }
        }

        await next(context);
    }

    // The request's origin: the Origin header if present, else the scheme+host(+port)
    // of the Referer. Null when neither is present (non-browser client).
    private static string? OriginOf(HttpRequest request)
    {
        if (request.Headers.TryGetValue("Origin", out var origin) && !string.IsNullOrEmpty(origin))
        {
            return origin.ToString();
        }

        if (request.Headers.TryGetValue("Referer", out var referer)
            && Uri.TryCreate(referer.ToString(), UriKind.Absolute, out var uri))
        {
            return uri.GetLeftPart(UriPartial.Authority); // scheme://host:port
        }

        return null;
    }
}
