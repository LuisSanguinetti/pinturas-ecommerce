using Backend.DataAccess.Repositories;
using Backend.Domain.Entities;

namespace Backend.BusinessLogic.Catalog;

public class SectionService(IRepository<Section> sections) : ISectionService
{
    public Task<IReadOnlyList<Section>> ListAsync() => sections.GetAllAsync();

    public async Task<Section> GetByIdAsync(Guid id)
        => await sections.GetByIdAsync(id) ?? throw new KeyNotFoundException($"Section '{id}' not found.");

    public async Task<Section> CreateAsync(string name, string slug)
    {
        var existing = await sections.FindAsync(s => s.Slug == slug);
        if (existing.Count > 0)
        {
            throw new InvalidOperationException($"A section with slug '{slug}' already exists.");
        }

        var section = new Section { Id = Guid.NewGuid(), Name = name, Slug = slug };
        await sections.AddAsync(section);
        await sections.SaveChangesAsync();
        return section;
    }

    public async Task<Section> UpdateAsync(Guid id, string name, string slug)
    {
        var section = await GetByIdAsync(id);
        section.Name = name;
        section.Slug = slug;
        sections.Update(section);
        await sections.SaveChangesAsync();
        return section;
    }

    public async Task DeleteAsync(Guid id)
    {
        var section = await GetByIdAsync(id);
        sections.Remove(section);
        await sections.SaveChangesAsync();
    }
}
