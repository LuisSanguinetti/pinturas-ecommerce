using Backend.BusinessLogic.Promotions;
using Backend.Domain.Entities;
using Backend.WebApi.Contracts;
using Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;

namespace Backend.WebApi.Controllers;

[ApiController]
[Route("api/promotions")]
public class PromotionsController(IPromotionService promotionService) : ControllerBase
{
    [HttpGet("active")]
    public async Task<ActionResult<IReadOnlyList<PromotionResponse>>> ListActive()
        => Ok((await promotionService.ListActiveAsync()).Select(ToResponse));

    [HttpGet]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<IReadOnlyList<PromotionResponse>>> ListAll()
        => Ok((await promotionService.ListAllAsync()).Select(ToResponse));

    [HttpGet("{id:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<PromotionResponse>> GetById(Guid id)
        => Ok(ToResponse(await promotionService.GetByIdAsync(id)));

    [HttpPost]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<PromotionResponse>> Create(PromotionRequest request)
    {
        if (!Enum.IsDefined(request.DiscountType))
        {
            return BadRequest($"'{(int)request.DiscountType}' is not a valid discount type.");
        }

        var promotion = await promotionService.CreateAsync(
            request.Name, request.DiscountType, request.Value, request.StartsAt, request.EndsAt);
        return CreatedAtAction(nameof(GetById), new { id = promotion.Id }, ToResponse(promotion));
    }

    [HttpPut("{id:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<PromotionResponse>> Update(Guid id, PromotionRequest request)
    {
        if (!Enum.IsDefined(request.DiscountType))
        {
            return BadRequest($"'{(int)request.DiscountType}' is not a valid discount type.");
        }

        return Ok(ToResponse(await promotionService.UpdateAsync(
            id, request.Name, request.DiscountType, request.Value, request.StartsAt, request.EndsAt)));
    }

    [HttpDelete("{id:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<IActionResult> Delete(Guid id)
    {
        await promotionService.DeleteAsync(id);
        return NoContent();
    }

    private static PromotionResponse ToResponse(Promotion promotion) => new(
        promotion.Id, promotion.Name, promotion.DiscountType, promotion.Value, promotion.StartsAt, promotion.EndsAt);
}
