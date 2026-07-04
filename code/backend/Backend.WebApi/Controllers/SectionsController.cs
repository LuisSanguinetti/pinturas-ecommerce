using Backend.BusinessLogic.Catalog;
using Backend.WebApi.Contracts;
using Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;

namespace Backend.WebApi.Controllers;

// Top-level store sections (Automotriz / Casa). Public GET drives the storefront's
// two-shop navigation; writes are admin-only (rarely used — sections are seeded).
[ApiController]
[Route("api/sections")]
public class SectionsController(ISectionService sectionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SectionResponse>>> List()
        => Ok((await sectionService.ListAsync()).Select(ToResponse));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SectionResponse>> GetById(Guid id)
        => Ok(ToResponse(await sectionService.GetByIdAsync(id)));

    [HttpPost]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<SectionResponse>> Create(SectionRequest request)
    {
        var section = await sectionService.CreateAsync(request.Name, request.Slug);
        return CreatedAtAction(nameof(GetById), new { id = section.Id }, ToResponse(section));
    }

    [HttpPut("{id:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<SectionResponse>> Update(Guid id, SectionRequest request)
        => Ok(ToResponse(await sectionService.UpdateAsync(id, request.Name, request.Slug)));

    [HttpDelete("{id:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<IActionResult> Delete(Guid id)
    {
        await sectionService.DeleteAsync(id);
        return NoContent();
    }

    private static SectionResponse ToResponse(Backend.Domain.Entities.Section section)
        => new(section.Id, section.Name, section.Slug);
}
