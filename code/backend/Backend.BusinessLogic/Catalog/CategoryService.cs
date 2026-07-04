using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Catalog;

public class CategoryService(IRepository<Category> categories) : ICategoryService
{
    public async Task<IReadOnlyList<Category>> ListAsync(Guid? sectionId)
        => sectionId is null
            ? await categories.GetAllAsync()
            : await categories.FindAsync(c => c.SectionId == sectionId);

    public async Task<Category> GetByIdAsync(Guid id)
        => await categories.GetByIdAsync(id) ?? throw new KeyNotFoundException($"Category '{id}' not found.");

    public async Task<Category> CreateAsync(string name, string slug, Guid? parentCategoryId, Guid? sectionId)
    {
        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = name,
            Slug = slug,
            ParentCategoryId = parentCategoryId,
            SectionId = sectionId,
        };

        await categories.AddAsync(category);
        await categories.SaveChangesAsync();
        return category;
    }

    public async Task<Category> UpdateAsync(Guid id, string name, string slug, Guid? parentCategoryId, Guid? sectionId)
    {
        var category = await GetByIdAsync(id);
        category.Name = name;
        category.Slug = slug;
        category.ParentCategoryId = parentCategoryId;
        category.SectionId = sectionId;

        categories.Update(category);
        await categories.SaveChangesAsync();
        return category;
    }

    public async Task DeleteAsync(Guid id)
    {
        var category = await GetByIdAsync(id);
        categories.Remove(category);
        await categories.SaveChangesAsync();
    }
}
