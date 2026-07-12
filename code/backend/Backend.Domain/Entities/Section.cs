using System.ComponentModel.DataAnnotations;
namespace Backend.Domain.Entities;

// Top-level split of the store into "two shops under one company" — e.g. Automotriz
// and Casa. A Section governs catalog navigation and presentation; categories nest
// within a section and each product belongs to one. Cart, checkout, payments and
// invoicing are SHARED across sections (one company / one RUT / one MVD Factura).
// Modeled as an entity (not an enum) so more sections can be added without a code change.
public class Section
{
    public Guid Id { get; set; }
    [MaxLength(200)]
    public required string Name { get; set; }
    [MaxLength(100)]
    public required string Slug { get; set; }

    public ICollection<Category> Categories { get; set; } = new List<Category>();
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
