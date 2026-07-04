using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Catalog;

public interface ISectionService
{
    Task<IReadOnlyList<Section>> ListAsync();
    Task<Section> GetByIdAsync(Guid id);
    Task<Section> CreateAsync(string name, string slug);
    Task<Section> UpdateAsync(Guid id, string name, string slug);
    Task DeleteAsync(Guid id);
}
