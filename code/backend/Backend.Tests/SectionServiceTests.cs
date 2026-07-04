using Backend.BusinessLogic.Catalog;
using Backend.Domain.Entities;

namespace Backend.Tests;

public class SectionServiceTests
{
    private static SectionService CreateService(Backend.DataAccess.Context.AppDbContext ctx)
        => new(TestDbContextFactory.Repo<Section>(ctx));

    [Fact]
    public async Task Create_ThenList_ReturnsSection()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var service = CreateService(ctx);

        await service.CreateAsync("Automotriz", "automotriz");

        var all = await service.ListAsync();
        Assert.Single(all);
        Assert.Equal("automotriz", all[0].Slug);
    }

    [Fact]
    public async Task Create_DuplicateSlug_Throws()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var service = CreateService(ctx);
        await service.CreateAsync("Casa", "casa");

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync("Casa 2", "casa"));
    }

    [Fact]
    public async Task Delete_RemovesSection()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var service = CreateService(ctx);
        var section = await service.CreateAsync("Casa", "casa");

        await service.DeleteAsync(section.Id);

        Assert.Empty(await service.ListAsync());
    }

    [Fact]
    public async Task GetById_Missing_Throws()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        await Assert.ThrowsAsync<KeyNotFoundException>(() => CreateService(ctx).GetByIdAsync(Guid.NewGuid()));
    }
}
