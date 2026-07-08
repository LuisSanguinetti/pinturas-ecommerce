using Backend.BusinessLogic.Promotions;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Backend.Tests;

public class PromotionServiceTests
{
    private static PromotionService CreateService(Backend.DataAccess.Context.AppDbContext ctx)
        => new(
            TestDbContextFactory.Repo<Promotion>(ctx),
            TestDbContextFactory.Repo<PromotionTarget>(ctx),
            TestDbContextFactory.Repo<Category>(ctx),
            new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());

    private static Promotion Active(DiscountType type, decimal value) => new()
    {
        Id = Guid.NewGuid(),
        Name = $"{type} {value}",
        DiscountType = type,
        Value = value,
        StartsAt = DateTime.UtcNow.AddDays(-1),
        EndsAt = DateTime.UtcNow.AddDays(1),
    };

    [Fact]
    public async Task NoActivePromotions_ReturnsZero()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        Assert.Equal(0m, await CreateService(ctx).CalculateBestDiscountAsync(500m));
    }

    [Fact]
    public async Task ExpiredPromotion_IsIgnored()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        ctx.Promotions.Add(new Promotion
        {
            Id = Guid.NewGuid(),
            Name = "old",
            DiscountType = DiscountType.Fixed,
            Value = 50m,
            StartsAt = DateTime.UtcNow.AddDays(-10),
            EndsAt = DateTime.UtcNow.AddDays(-5),
        });
        await ctx.SaveChangesAsync();

        Assert.Equal(0m, await CreateService(ctx).CalculateBestDiscountAsync(500m));
    }

    [Fact]
    public async Task ReturnsBestOfMultipleActivePromotions()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        ctx.Promotions.Add(Active(DiscountType.Percentage, 10m)); // 10% of 200 = 20
        ctx.Promotions.Add(Active(DiscountType.Fixed, 30m));        // 30
        await ctx.SaveChangesAsync();

        Assert.Equal(30m, await CreateService(ctx).CalculateBestDiscountAsync(200m));
    }

    [Fact]
    public async Task DiscountNeverExceedsSubtotal()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        ctx.Promotions.Add(Active(DiscountType.Fixed, 500m));
        await ctx.SaveChangesAsync();

        Assert.Equal(80m, await CreateService(ctx).CalculateBestDiscountAsync(80m));
    }

    [Fact]
    public async Task Create_PersistsStackableAndTargets()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var sectionId = Guid.NewGuid();
        var service = CreateService(ctx);

        var promotion = await service.CreateAsync(
            "Casa",
            DiscountType.Percentage,
            15m,
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow.AddDays(1),
            stackable: true,
            [new PromotionTargetInput(PromotionTargetType.Section, sectionId)]);

        var saved = await service.GetByIdAsync(promotion.Id);

        Assert.True(saved.Stackable);
        var target = Assert.Single(saved.Targets);
        Assert.Equal(PromotionTargetType.Section, target.TargetType);
        Assert.Equal(sectionId, target.TargetId);
    }

    [Fact]
    public async Task Update_ReplacesTargets()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var service = CreateService(ctx);
        var oldCategoryId = Guid.NewGuid();
        var newBrandId = Guid.NewGuid();

        var promotion = await service.CreateAsync(
            "Old",
            DiscountType.Fixed,
            20m,
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow.AddDays(1),
            stackable: false,
            [new PromotionTargetInput(PromotionTargetType.Category, oldCategoryId)]);

        await service.UpdateAsync(
            promotion.Id,
            "New",
            DiscountType.Percentage,
            10m,
            DateTime.UtcNow.AddDays(-2),
            DateTime.UtcNow.AddDays(2),
            stackable: true,
            [new PromotionTargetInput(PromotionTargetType.Brand, newBrandId)]);

        var saved = await service.GetByIdAsync(promotion.Id);

        Assert.Equal("New", saved.Name);
        Assert.True(saved.Stackable);
        var target = Assert.Single(saved.Targets);
        Assert.Equal(PromotionTargetType.Brand, target.TargetType);
        Assert.Equal(newBrandId, target.TargetId);
        Assert.Equal(1, await ctx.PromotionTargets.CountAsync());
    }

    [Fact]
    public async Task ProductTarget_AppliesOnlyToThatProduct()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        var service = CreateService(ctx);
        var targetedProductId = Guid.NewGuid();
        var otherProductId = Guid.NewGuid();

        await service.CreateAsync(
            "Producto",
            DiscountType.Percentage,
            25m,
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow.AddDays(1),
            stackable: false,
            [new PromotionTargetInput(PromotionTargetType.Product, targetedProductId)]);

        var evaluator = await service.BuildEvaluatorAsync();

        Assert.Equal(25m, evaluator.LineDiscount(null, null, null, targetedProductId, 100m));
        Assert.Equal(0m, evaluator.LineDiscount(null, null, null, otherProductId, 100m));
    }

    // --- Anti-exploit (the "Columbia" infinite-stacking-to-free/negative bug) ---

    [Fact]
    public async Task StackedPromotions_CannotDiscountBelowZero()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        // Five stackable 50%-off store-wide promotions => 250% nominal discount.
        for (var i = 0; i < 5; i++)
        {
            var p = Active(DiscountType.Percentage, 50m);
            p.Stackable = true;
            ctx.Promotions.Add(p);
        }
        await ctx.SaveChangesAsync();

        var evaluator = await CreateService(ctx).BuildEvaluatorAsync();
        var discount = evaluator.LineDiscount(null, null, null, Guid.NewGuid(), 100m);

        Assert.Equal(100m, discount);       // capped at the line net...
        Assert.True(100m - discount >= 0m); // ...so the price is never negative
    }

    [Fact]
    public async Task PercentageOver100_AndFixedOverNet_AreCapped()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        ctx.Promotions.Add(Active(DiscountType.Percentage, 500m)); // 500% off
        ctx.Promotions.Add(Active(DiscountType.Fixed, 9999m));     // $9999 off a $50 line
        await ctx.SaveChangesAsync();

        var evaluator = await CreateService(ctx).BuildEvaluatorAsync();

        Assert.Equal(50m, evaluator.LineDiscount(null, null, null, Guid.NewGuid(), 50m));
    }

    [Fact]
    public async Task MaxDiscountPercent_CapsTotalDiscount()
    {
        using var ctx = TestDbContextFactory.CreateContext();
        ctx.Promotions.Add(Active(DiscountType.Percentage, 100m)); // 100% off
        await ctx.SaveChangesAsync();

        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Promotions:MaxDiscountPercent"] = "60" })
            .Build();
        var service = new PromotionService(
            TestDbContextFactory.Repo<Promotion>(ctx),
            TestDbContextFactory.Repo<PromotionTarget>(ctx),
            TestDbContextFactory.Repo<Category>(ctx),
            config);
        var evaluator = await service.BuildEvaluatorAsync();

        // 100% nominal, but the configured 60% cap wins.
        Assert.Equal(60m, evaluator.LineDiscount(null, null, null, Guid.NewGuid(), 100m));
    }
}
