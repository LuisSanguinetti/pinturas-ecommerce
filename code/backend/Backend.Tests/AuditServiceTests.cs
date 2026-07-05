using Backend.BusinessLogic.Auditing;
using Backend.Domain.Entities;

namespace Backend.Tests;

public class AuditServiceTests
{
    private static AuditService CreateService(Backend.DataAccess.Context.AppDbContext ctx)
        => new(TestDbContextFactory.Repo<AuditLog>(ctx));

    [Fact]
    public async Task Record_PersistsEntry()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var service = CreateService(ctx);

        await service.RecordAsync(Guid.NewGuid(), "admin@test.com", "POST", "/api/brands", 200);

        var entry = Assert.Single(ctx.AuditLogs);
        Assert.Equal("admin@test.com", entry.ActorEmail);
        Assert.Equal("POST", entry.Method);
        Assert.Equal("/api/brands", entry.Path);
        Assert.Equal(200, entry.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsNewestFirst_Paged()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var service = CreateService(ctx);

        await service.RecordAsync(null, "a@test.com", "POST", "/api/brands", 200);
        await Task.Delay(5);
        await service.RecordAsync(null, "b@test.com", "DELETE", "/api/brands/x", 204);

        var page = await service.ListAsync(1, 10);

        Assert.Equal(2, page.Total);
        Assert.Equal("b@test.com", page.Items[0].ActorEmail); // newest first
    }
}
