using Backend.BusinessLogic.Auth;
using Backend.DataAccess.Context;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Backend.WebApi.Startup;

// Applies pending migrations and seeds bootstrap data on startup so the
// admin-gated endpoints are reachable on a fresh database.
//
// Reference data (sections) is always seeded. The initial admin is handled
// environment-aware (see SeedAdminAsync): a known dev default in Development,
// but Production must supply real credentials via config/env vars and will
// refuse to boot with the committed placeholder password.
public static class DbInitializer
{
    // The dev-only default committed in appsettings.Development.json. Guarded so it
    // can never silently become a real admin outside Development.
    private const string PlaceholderPassword = "ChangeMe_123!";
    private const long MigrationLockKey = 5426702478142961L;

    public static async Task InitializeAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;

        var db = services.GetRequiredService<AppDbContext>();
        if (db.Database.IsNpgsql())
        {
            await db.Database.OpenConnectionAsync();
            try
            {
                await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_lock({0})", MigrationLockKey);
                await db.Database.MigrateAsync();
                await SeedSectionsAsync(db);
                await SeedAdminAsync(app, db, services);
                await SeedDemoDataAsync(app, db, services);
            }
            finally
            {
                await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_unlock({0})", MigrationLockKey);
                await db.Database.CloseConnectionAsync();
            }

            return;
        }

        await db.Database.MigrateAsync();
        await SeedSectionsAsync(db);
        await SeedAdminAsync(app, db, services);
        await SeedDemoDataAsync(app, db, services);
    }

    // Development-only: fills every domain object with a demo catalog + a sample
    // order so a fresh dev DB shows the whole system. Idempotent and never runs
    // outside Development (see DemoDataSeeder).
    private static async Task SeedDemoDataAsync(WebApplication app, AppDbContext db, IServiceProvider services)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        var hasher = services.GetRequiredService<IPasswordHasherService>();
        await DemoDataSeeder.SeedAsync(db, hasher);
    }

    private static async Task SeedAdminAsync(WebApplication app, AppDbContext db, IServiceProvider services)
    {
        var config = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbInitializer));

        var email = config["Seed:Admin:Email"];
        var password = config["Seed:Admin:Password"];
        var fullName = config["Seed:Admin:FullName"];

        // No admin configured. Expected in Production unless credentials are provided
        // via env vars (Seed__Admin__Email / Seed__Admin__Password) — provision manually otherwise.
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No Seed:Admin credentials configured — skipping initial admin seed.");
            return;
        }

        // Keep in sync with AuthService's email normalization (lowercased storage).
        email = email.Trim().ToLowerInvariant();

        // Fail fast: never let the committed dev placeholder become a real admin in a
        // non-Development environment.
        if (!app.Environment.IsDevelopment() && password == PlaceholderPassword)
        {
            throw new InvalidOperationException(
                "Refusing to seed the default placeholder admin password outside Development. " +
                "Set Seed:Admin:Password (e.g. the Seed__Admin__Password environment variable) to a real secret.");
        }

        if (await db.Customers.AnyAsync(c => c.Email == email))
        {
            return;
        }

        var hasher = services.GetRequiredService<IPasswordHasherService>();
        var admin = new Customer
        {
            Id = Guid.NewGuid(),
            Email = email,
            FullName = string.IsNullOrWhiteSpace(fullName) ? "Store Admin" : fullName,
            Role = CustomerRole.Admin,
            PasswordHash = string.Empty,
        };
        admin.PasswordHash = hasher.Hash(admin, password);

        db.Customers.Add(admin);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded initial admin '{Email}'.", email);
    }

    // Seeds the two governing store sections. Idempotent (matched on slug) so more
    // can be added later via the admin without disturbing these.
    private static async Task SeedSectionsAsync(AppDbContext db)
    {
        var defaults = new[]
        {
            ("Automotriz", "automotriz"),
            ("Casa", "casa"),
        };

        foreach (var (name, slug) in defaults)
        {
            if (!await db.Sections.AnyAsync(s => s.Slug == slug))
            {
                db.Sections.Add(new Section { Id = Guid.NewGuid(), Name = name, Slug = slug });
            }
        }

        await db.SaveChangesAsync();
    }
}
