using System.Text;
using Backend.BusinessLogic.Importing;
using Backend.DataAccess.Context;
using Backend.Domain.Entities;

namespace Backend.Tests;

public class ProductImporterTests
{
    private static ProductImporter CreateImporter(AppDbContext ctx)
        => new([new CsvProductImportParser()], TestDbContextFactory.Repo<Product>(ctx));

    private static Stream Csv(string body) => new MemoryStream(Encoding.UTF8.GetBytes(body));

    private const string Header = "code,name,unitPrice,ivaRate,imesiRate\n";

    [Fact]
    public async Task Import_InsertsNewProducts()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var csv = Header + "ABC,Latex White,150.5,0.22,0\nDEF,Enamel,200,0.22,0\n";

        var result = await CreateImporter(ctx).ImportAsync("csv", Csv(csv), dryRun: false);

        Assert.Equal(2, result.Inserted);
        Assert.Equal(2, ctx.Products.Count());
    }

    [Fact]
    public async Task Import_IsIdempotent_UpdatesChangedPriceOnly()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        await CreateImporter(ctx).ImportAsync("csv", Csv(Header + "ABC,Latex White,150,0.22,0\n"), dryRun: false);

        // Re-run with a changed price for the same code.
        var result = await CreateImporter(ctx).ImportAsync("csv", Csv(Header + "ABC,Latex White,175,0.22,0\n"), dryRun: false);

        Assert.Equal(0, result.Inserted);
        Assert.Equal(1, result.Updated);
        Assert.Single(ctx.Products);
        Assert.Equal(175m, ctx.Products.First().BasePrice);
    }

    [Fact]
    public async Task Import_DryRun_PersistsNothing()
    {
        using var ctx = TestDbContextFactory.CreateContext();

        var result = await CreateImporter(ctx).ImportAsync("csv", Csv(Header + "ABC,Latex,150,0.22,0\n"), dryRun: true);

        Assert.Equal(1, result.Inserted);
        Assert.True(result.DryRun);
        Assert.Empty(ctx.Products);
    }

    [Fact]
    public async Task Import_DoesNotOverwriteAdminAuthoredFields()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        // Existing product already has admin-authored description + image.
        ctx.Products.Add(new Product
        {
            Id = Guid.NewGuid(),
            Code = "ABC",
            Name = "Old Name",
            Description = "Admin description",
            ImageUrl = "https://cdn/img.jpg",
            BasePrice = 100m,
            IvaRate = 0.22m,
        });
        await ctx.SaveChangesAsync();

        await CreateImporter(ctx).ImportAsync("csv", Csv(Header + "ABC,New Name,120,0.22,0\n"), dryRun: false);

        var product = ctx.Products.Single(p => p.Code == "ABC");
        Assert.Equal("New Name", product.Name);      // invoicing field updated
        Assert.Equal(120m, product.BasePrice);        // invoicing field updated
        Assert.Equal("Admin description", product.Description); // preserved
        Assert.Equal("https://cdn/img.jpg", product.ImageUrl); // preserved
    }

    [Fact]
    public async Task Import_UnknownFormat_Throws()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        await Assert.ThrowsAsync<ArgumentException>(
            () => CreateImporter(ctx).ImportAsync("xlsx", Csv(Header), dryRun: true));
    }
}
