using Backend.BusinessLogic.Catalog;
using Backend.WebApi.Contracts;
using Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;

namespace Backend.WebApi.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> List()
        => Ok((await categoryService.ListAsync()).Select(ToResponse));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CategoryResponse>> GetById(Guid id)
        => Ok(ToResponse(await categoryService.GetByIdAsync(id)));

    [HttpPost]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<CategoryResponse>> Create(CategoryRequest request)
    {
        var category = await categoryService.CreateAsync(request.Name, request.Slug, request.ParentCategoryId);
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, ToResponse(category));
    }

    [HttpPut("{id:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<CategoryResponse>> Update(Guid id, CategoryRequest request)
        => Ok(ToResponse(await categoryService.UpdateAsync(id, request.Name, request.Slug, request.ParentCategoryId)));

    [HttpDelete("{id:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<IActionResult> Delete(Guid id)
    {
        await categoryService.DeleteAsync(id);
        return NoContent();
    }

    private static CategoryResponse ToResponse(Backend.Domain.Entities.Category category)
        => new(category.Id, category.Name, category.Slug, category.ParentCategoryId);
}
