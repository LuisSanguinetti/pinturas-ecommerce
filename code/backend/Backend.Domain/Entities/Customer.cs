using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Customer
{
    public Guid Id { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required string FullName { get; set; }
    public CustomerRole Role { get; set; } = CustomerRole.Customer;

    public Cart? Cart { get; set; }
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
