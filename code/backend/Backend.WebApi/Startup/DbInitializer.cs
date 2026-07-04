using Backend.BusinessLogic.Auth;
using Backend.DataAccess.Context;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Backend.WebApi.Startup;

// Applies pending migrations and seeds the initial admin on startup, so the
// admin-gated endpoints are reachable on a fresh database. The seed admin's
// credentials come from configuration (Seed:Admin) — change them per environment.
public static class DbInitializer
{
    public static async Task InitializeAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;

        var db = services.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        await SeedSectionsAsync(db);

        var config = services.GetRequiredService<IConfiguration>();
        var email = config["Seed:Admin:Email"];
        var password = config["Seed:Admin:Password"];
        var fullName = config["Seed:Admin:FullName"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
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
