using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Catalog;

public interface IBrandService
{
    Task<IReadOnlyList<Brand>> ListAsync();
    Task<Brand> GetByIdAsync(Guid id);
    Task<Brand> CreateAsync(string name);
    Task<Brand> UpdateAsync(Guid id, string name);
    Task DeleteAsync(Guid id);
}
