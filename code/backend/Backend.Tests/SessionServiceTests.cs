using Backend.BusinessLogic.Sessions;
using Backend.Domain.Entities;

namespace Backend.Tests;

public class SessionServiceTests
{
    private static SessionService CreateService(Backend.DataAccess.Context.AppDbContext ctx)
        => new(TestDbContextFactory.Repo<Session>(ctx));

    [Fact]
    public async Task GetCustomerId_ReturnsNull_ForExpiredSession()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var expired = new Session
        {
            Id = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow.AddHours(-24),
            ExpiresAt = DateTime.UtcNow.AddHours(-1),
        };
        ctx.Sessions.Add(expired);
        await ctx.SaveChangesAsync();

        Assert.Null(await CreateService(ctx).GetCustomerIdAsync(expired.Id));
    }

    [Fact]
    public async Task PurgeExpired_RemovesOnlyExpiredSessions()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var expired = new Session
        {
            Id = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow.AddHours(-24),
            ExpiresAt = DateTime.UtcNow.AddHours(-1),
        };
        var live = new Session
        {
            Id = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddHours(6),
        };
        ctx.Sessions.AddRange(expired, live);
        await ctx.SaveChangesAsync();

        var removed = await CreateService(ctx).PurgeExpiredAsync();

        Assert.Equal(1, removed);
        Assert.Single(ctx.Sessions);
        Assert.Equal(live.Id, ctx.Sessions.Single().Id);
    }
}
