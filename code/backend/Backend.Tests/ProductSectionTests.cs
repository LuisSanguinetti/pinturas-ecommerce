using Backend.BusinessLogic.Catalog;
using Backend.BusinessLogic.Promotions;
using Backend.Domain.Entities;

namespace Backend.Tests;

public class ProductSectionTests
{
    private static ProductService CreateService(Backend.DataAccess.Context.AppDbContext ctx)
        => new(
            TestDbContextFactory.Repo<Product>(ctx),
            TestDbContextFactory.Repo<Variant>(ctx),
            TestDbContextFactory.Repo<Inventory>(ctx),
            new PromotionService(
                TestDbContextFactory.Repo<Promotion>(ctx),
                TestDbContextFactory.Repo<PromotionTarget>(ctx),
                TestDbContextFactory.Repo<Category>(ctx),
                new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build()));

    [Fact]
    public async Task List_FiltersBySection()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var automotriz = new Section { Id = Guid.NewGuid(), Name = "Automotriz", Slug = "automotriz" };
        var casa = new Section { Id = Guid.NewGuid(), Name = "Casa", Slug = "casa" };
        ctx.Sections.AddRange(automotriz, casa);
        await ctx.SaveChangesAsync();

        var service = CreateService(ctx);
        await service.CreateAsync("A1", "Car Wax", null, automotriz.Id, null, null, 100m, 0.22m, 0m, null);
        await service.CreateAsync("A2", "Brake Cleaner", null, automotriz.Id, null, null, 100m, 0.22m, 0m, null);
        await service.CreateAsync("C1", "Wall Paint", null, casa.Id, null, null, 100m, 0.22m, 0m, null);

        var automotrizProducts = await service.ListAsync(automotriz.Id, null, null, null, 1, 20);
        var casaProducts = await service.ListAsync(casa.Id, null, null, null, 1, 20);

        Assert.Equal(2, automotrizProducts.Total);
        Assert.Equal(1, casaProducts.Total);
        Assert.All(automotrizProducts.Items, l => Assert.Equal(automotriz.Id, l.Product.SectionId));
    }

    [Fact]
    public async Task List_WithoutSection_ReturnsAll()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var section = new Section { Id = Guid.NewGuid(), Name = "Casa", Slug = "casa" };
        ctx.Sections.Add(section);
        await ctx.SaveChangesAsync();

        var service = CreateService(ctx);
        await service.CreateAsync("C1", "Wall Paint", null, section.Id, null, null, 100m, 0.22m, 0m, null);
        await service.CreateAsync("U1", "Unassigned", null, null, null, null, 100m, 0.22m, 0m, null);

        var all = await service.ListAsync(null, null, null, null, 1, 20);

        Assert.Equal(2, all.Total);
    }
}
