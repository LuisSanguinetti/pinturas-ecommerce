using Backend.BusinessLogic.Catalog;
using Backend.WebApi.Contracts;
using Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;

namespace Backend.WebApi.Controllers;

[ApiController]
[Route("api/brands")]
public class BrandsController(IBrandService brandService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BrandResponse>>> List()
        => Ok((await brandService.ListAsync()).Select(ToResponse));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BrandResponse>> GetById(Guid id)
        => Ok(ToResponse(await brandService.GetByIdAsync(id)));

    [HttpPost]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<BrandResponse>> Create(BrandRequest request)
    {
        var brand = await brandService.CreateAsync(request.Name);
        return CreatedAtAction(nameof(GetById), new { id = brand.Id }, ToResponse(brand));
    }

    [HttpPut("{id:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<BrandResponse>> Update(Guid id, BrandRequest request)
        => Ok(ToResponse(await brandService.UpdateAsync(id, request.Name)));

    [HttpDelete("{id:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<IActionResult> Delete(Guid id)
    {
        await brandService.DeleteAsync(id);
        return NoContent();
    }

    private static BrandResponse ToResponse(Backend.Domain.Entities.Brand brand) => new(brand.Id, brand.Name);
}
