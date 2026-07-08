using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Backend.DataAccess.Context;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Variant> Variants => Set<Variant>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<PromotionTarget> PromotionTargets => Set<PromotionTarget>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>().HasIndex(p => p.Code).IsUnique();
        modelBuilder.Entity<Customer>().HasIndex(c => c.Email).IsUnique();
        modelBuilder.Entity<Section>().HasIndex(s => s.Slug).IsUnique();
        modelBuilder.Entity<AuditLog>().HasIndex(a => a.Timestamp);

        // Section relationships. Deleting a section must not cascade-delete its
        // products/categories — those just become unassigned (SetNull).
        modelBuilder.Entity<Product>()
            .HasOne(p => p.Section)
            .WithMany(s => s.Products)
            .HasForeignKey(p => p.SectionId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Category>()
            .HasOne(c => c.Section)
            .WithMany(s => s.Categories)
            .HasForeignKey(c => c.SectionId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Customer>()
            .Property(c => c.Role)
            .HasConversion<int>();

        // Guards against overselling under concurrent orders using Postgres's
        // built-in xmin system column as the concurrency token.
        // Guarded to Postgres so the in-memory provider used by unit tests isn't
        // asked to map the Postgres-specific xmin system column.
        if (Database.IsNpgsql())
        {
            modelBuilder.Entity<Inventory>()
                .Property<uint>("xmin")
                .HasColumnName("xmin")
                .IsRowVersion();
        }

        modelBuilder.Entity<Category>()
            .HasOne(c => c.ParentCategory)
            .WithMany(c => c.SubCategories)
            .HasForeignKey(c => c.ParentCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Order>()
            .Property(o => o.Status)
            .HasConversion<int>();

        modelBuilder.Entity<Order>()
            .Property(o => o.DeliveryMethod)
            .HasConversion<int>();

        modelBuilder.Entity<Payment>()
            .Property(p => p.Status)
            .HasConversion<int>();

        modelBuilder.Entity<Invoice>()
            .Property(i => i.Status)
            .HasConversion<int>();

        modelBuilder.Entity<Promotion>()
            .Property(p => p.DiscountType)
            .HasConversion<int>();

        modelBuilder.Entity<PromotionTarget>()
            .Property(t => t.TargetType)
            .HasConversion<int>();

        // Deleting a promotion removes its targeting rules.
        modelBuilder.Entity<PromotionTarget>()
            .HasOne(t => t.Promotion)
            .WithMany(p => p.Targets)
            .HasForeignKey(t => t.PromotionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
