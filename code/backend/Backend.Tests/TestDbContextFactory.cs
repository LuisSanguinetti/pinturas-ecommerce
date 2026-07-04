using Backend.DataAccess.Context;
using Backend.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests;

// Builds an isolated in-memory AppDbContext per test. All Repository<T> instances
// in a test must share the SAME context so their changes are visible to each other.
internal static class TestDbContextFactory
{
    public static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"test-{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    public static IRepository<T> Repo<T>(AppDbContext context) where T : class => new Repository<T>(context);
}
