using System.ComponentModel.DataAnnotations;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Customer
{
    public Guid Id { get; set; }
    [MaxLength(320)]
    public required string Email { get; set; }
    [MaxLength(500)]
    public required string PasswordHash { get; set; }
    [MaxLength(200)]
    public required string FullName { get; set; }
    public CustomerRole Role { get; set; } = CustomerRole.Customer;

    public Cart? Cart { get; set; }
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
