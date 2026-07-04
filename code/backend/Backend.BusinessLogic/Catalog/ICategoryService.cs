using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Catalog;

public interface ICategoryService
{
    Task<IReadOnlyList<Category>> ListAsync(Guid? sectionId);
    Task<Category> GetByIdAsync(Guid id);
    Task<Category> CreateAsync(string name, string slug, Guid? parentCategoryId, Guid? sectionId);
    Task<Category> UpdateAsync(Guid id, string name, string slug, Guid? parentCategoryId, Guid? sectionId);
    Task DeleteAsync(Guid id);
}
