using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Auth;

public interface IPasswordHasherService
{
    string Hash(Customer customer, string plainTextPassword);
    bool Verify(Customer customer, string plainTextPassword);
}
