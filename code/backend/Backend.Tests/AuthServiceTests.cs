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

    [Fact]
    public async Task Login_IsCaseInsensitiveOnEmail()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var auth = CreateService(ctx);
        await auth.RegisterAsync("User@Test.com", "Sup3rSecret!", "Test User");

        var result = await auth.LoginAsync("user@test.COM", "Sup3rSecret!");

        Assert.Equal("user@test.com", result.Customer.Email); // stored normalized
    }

    [Fact]
    public async Task ChangePassword_UpdatesHash_AndOldPasswordStopsWorking()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var auth = CreateService(ctx);
        var registered = await auth.RegisterAsync("user@test.com", "OldPassw0rd!", "Test User");

        await auth.ChangePasswordAsync(registered.Customer.Id, "OldPassw0rd!", "NewPassw0rd!");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => auth.LoginAsync("user@test.com", "OldPassw0rd!"));
        var login = await auth.LoginAsync("user@test.com", "NewPassw0rd!");
        Assert.Equal(registered.Customer.Id, login.Customer.Id);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_Throws()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var auth = CreateService(ctx);
        var registered = await auth.RegisterAsync("user@test.com", "OldPassw0rd!", "Test User");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => auth.ChangePasswordAsync(registered.Customer.Id, "not-the-password", "NewPassw0rd!"));
    }
}
