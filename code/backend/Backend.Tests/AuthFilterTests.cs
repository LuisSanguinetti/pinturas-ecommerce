using Backend.BusinessLogic.Sessions;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.WebApi.Auth;
using Backend.WebApi.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;

namespace Backend.Tests;

public class AuthFilterTests
{
    [Fact]
    public async Task SessionAuthFilter_AcceptsHttpOnlyCookieToken()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var customerId = Guid.NewGuid();
        var token = await SeedSessionAsync(ctx, customerId, CustomerRole.Customer);
        var filter = new SessionAuthFilter(new SessionService(TestDbContextFactory.Repo<Session>(ctx)));
        var authContext = CreateAuthorizationContext();
        authContext.HttpContext.Request.Headers.Cookie = $"{SessionCookie.Name}={token}";

        await filter.OnAuthorizationAsync(authContext);

        Assert.Null(authContext.Result);
        Assert.Equal(customerId, authContext.HttpContext.Items[SessionAuthFilter.CustomerIdItemKey]);
    }

    [Fact]
    public async Task SessionAuthFilter_RejectsMissingToken()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var filter = new SessionAuthFilter(new SessionService(TestDbContextFactory.Repo<Session>(ctx)));
        var authContext = CreateAuthorizationContext();

        await filter.OnAuthorizationAsync(authContext);

        Assert.IsType<UnauthorizedResult>(authContext.Result);
    }

    [Fact]
    public async Task AdminAuthFilter_ForbidsNonAdmin()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var token = await SeedSessionAsync(ctx, Guid.NewGuid(), CustomerRole.Customer);
        var filter = new AdminAuthFilter(
            new SessionService(TestDbContextFactory.Repo<Session>(ctx)),
            TestDbContextFactory.Repo<Customer>(ctx));
        var authContext = CreateAuthorizationContext();
        authContext.HttpContext.Request.Headers["X-Session-Token"] = token.ToString();

        await filter.OnAuthorizationAsync(authContext);

        var result = Assert.IsType<StatusCodeResult>(authContext.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, result.StatusCode);
    }

    [Fact]
    public async Task AdminAuthFilter_AllowsAdmin()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var customerId = Guid.NewGuid();
        var token = await SeedSessionAsync(ctx, customerId, CustomerRole.Admin);
        var filter = new AdminAuthFilter(
            new SessionService(TestDbContextFactory.Repo<Session>(ctx)),
            TestDbContextFactory.Repo<Customer>(ctx));
        var authContext = CreateAuthorizationContext();
        authContext.HttpContext.Request.Headers["X-Session-Token"] = token.ToString();

        await filter.OnAuthorizationAsync(authContext);

        Assert.Null(authContext.Result);
        Assert.Equal(customerId, authContext.HttpContext.Items[SessionAuthFilter.CustomerIdItemKey]);
        Assert.Equal("admin@test.com", authContext.HttpContext.Items[SessionAuthFilter.ActorEmailItemKey]);
    }

    private static AuthorizationFilterContext CreateAuthorizationContext()
    {
        var httpContext = new DefaultHttpContext();
        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        return new AuthorizationFilterContext(actionContext, []);
    }

    private static async Task<Guid> SeedSessionAsync(
        Backend.DataAccess.Context.AppDbContext ctx,
        Guid customerId,
        CustomerRole role)
    {
        var token = Guid.NewGuid();
        ctx.Customers.Add(new Customer
        {
            Id = customerId,
            Email = role == CustomerRole.Admin ? "admin@test.com" : "user@test.com",
            FullName = "Test User",
            PasswordHash = "hash",
            Role = role,
        });
        ctx.Sessions.Add(new Session
        {
            Id = token,
            CustomerId = customerId,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
        });
        await ctx.SaveChangesAsync();
        return token;
    }
}
