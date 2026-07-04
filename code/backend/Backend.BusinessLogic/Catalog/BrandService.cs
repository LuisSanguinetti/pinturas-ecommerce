using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Catalog;

public class BrandService(IRepository<Brand> brands) : IBrandService
{
    public Task<IReadOnlyList<Brand>> ListAsync() => brands.GetAllAsync();

    public async Task<Brand> GetByIdAsync(Guid id)
        => await brands.GetByIdAsync(id) ?? throw new KeyNotFoundException($"Brand '{id}' not found.");

    public async Task<Brand> CreateAsync(string name)
    {
        var brand = new Brand { Id = Guid.NewGuid(), Name = name };
        await brands.AddAsync(brand);
        await brands.SaveChangesAsync();
        return brand;
    }

    public async Task<Brand> UpdateAsync(Guid id, string name)
    {
        var brand = await GetByIdAsync(id);
        brand.Name = name;
        brands.Update(brand);
        await brands.SaveChangesAsync();
        return brand;
    }

    public async Task DeleteAsync(Guid id)
    {
        var brand = await GetByIdAsync(id);
        brands.Remove(brand);
        await brands.SaveChangesAsync();
    }
}
