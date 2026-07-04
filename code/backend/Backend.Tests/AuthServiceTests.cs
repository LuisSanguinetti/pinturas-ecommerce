using Backend.BusinessLogic.Auth;
using Backend.BusinessLogic.Sessions;
using Backend.Domain.Entities;

namespace Backend.Tests;

public class AuthServiceTests
{
    private static AuthService CreateService(Backend.DataAccess.Context.AppDbContext ctx)
    {
        var customers = TestDbContextFactory.Repo<Customer>(ctx);
        var sessions = TestDbContextFactory.Repo<Session>(ctx);
        var hasher = new PasswordHasherService();
        var sessionService = new SessionService(sessions);
        return new AuthService(customers, hasher, sessionService);
    }

    [Fact]
    public async Task Register_ThenLogin_Succeeds_AndPasswordIsHashed()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var auth = CreateService(ctx);

        var registered = await auth.RegisterAsync("user@test.com", "Sup3rSecret!", "Test User");
        Assert.NotEqual(Guid.Empty, registered.SessionToken);
        Assert.NotEqual("Sup3rSecret!", registered.Customer.PasswordHash);

        var loggedIn = await auth.LoginAsync("user@test.com", "Sup3rSecret!");
        Assert.Equal(registered.Customer.Id, loggedIn.Customer.Id);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Throws()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var auth = CreateService(ctx);

        await auth.RegisterAsync("dup@test.com", "Sup3rSecret!", "First");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => auth.RegisterAsync("dup@test.com", "Another1!", "Second"));
    }

    [Fact]
    public async Task Login_WrongPassword_Throws()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var auth = CreateService(ctx);
        await auth.RegisterAsync("user@test.com", "Sup3rSecret!", "Test User");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => auth.LoginAsync("user@test.com", "wrong-password"));
    }
}
