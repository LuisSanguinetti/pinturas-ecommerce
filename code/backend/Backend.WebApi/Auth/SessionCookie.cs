namespace Backend.WebApi.Auth;

public static class SessionCookie
{
    public const string Name = "pinturas-session";

    public static CookieOptions Options(IWebHostEnvironment environment, IConfiguration configuration)
    {
        // Dev serves storefront + API on localhost (same-site across ports) over plain
        // HTTP, where a Secure / SameSite=None cookie would be dropped by the browser —
        // so force the safe local combo regardless of config.
        if (environment.IsDevelopment())
        {
            return Build(SameSiteMode.Lax, secure: false);
        }

        // Production default is None so a cross-site storefront (a separate domain, or
        // raw *.onrender.com subdomains — onrender.com is a public suffix, so those are
        // cross-site) still receives the cookie on credentialed fetches. Once the
        // storefront and API share a registrable domain (e.g. www.pinturas.uy +
        // api.pinturas.uy) set Cookies:SameSite=Lax to regain CSRF protection.
        var sameSite = ParseSameSite(configuration["Cookies:SameSite"], SameSiteMode.None);
        return Build(sameSite, secure: true);
    }

    private static CookieOptions Build(SameSiteMode sameSite, bool secure) => new()
    {
        HttpOnly = true,
        Secure = secure,
        SameSite = sameSite,
        Path = "/",
        MaxAge = TimeSpan.FromHours(12),
    };

    private static SameSiteMode ParseSameSite(string? value, SameSiteMode fallback) =>
        value?.Trim().ToLowerInvariant() switch
        {
            "none" => SameSiteMode.None,
            "lax" => SameSiteMode.Lax,
            "strict" => SameSiteMode.Strict,
            _ => fallback,
        };
}
