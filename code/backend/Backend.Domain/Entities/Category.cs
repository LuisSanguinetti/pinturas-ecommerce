using System.ComponentModel.DataAnnotations;
namespace Backend.Domain.Entities;

public class Category
{
    public Guid Id { get; set; }
    public Guid? ParentCategoryId { get; set; }

    // The section this category belongs to (Automotriz / Casa). Nullable so it can be
    // assigned in the admin panel. Categories are organized per section for navigation.
    public Guid? SectionId { get; set; }

    [MaxLength(200)]
    public required string Name { get; set; }
    [MaxLength(100)]
    public required string Slug { get; set; }

    public Category? ParentCategory { get; set; }
    public Section? Section { get; set; }
    public ICollection<Category> SubCategories { get; set; } = new List<Category>();
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
