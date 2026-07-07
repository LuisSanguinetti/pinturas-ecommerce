using System.ComponentModel.DataAnnotations;
namespace Backend.Domain.Entities;

public class Brand
{
    public Guid Id { get; set; }
    [MaxLength(200)]
    public required string Name { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
