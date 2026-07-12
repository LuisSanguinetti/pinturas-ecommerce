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
        if (!ValidateTargets(request.Targets, out var error))
        {
            return BadRequest(error);
        }

        var promotion = await promotionService.CreateAsync(
            request.Name,
            request.DiscountType,
            request.Value,
            request.StartsAt,
            request.EndsAt,
            request.Stackable,
            ToInputs(request.Targets));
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
        if (!ValidateTargets(request.Targets, out var error))
        {
            return BadRequest(error);
        }

        return Ok(ToResponse(await promotionService.UpdateAsync(
            id,
            request.Name,
            request.DiscountType,
            request.Value,
            request.StartsAt,
            request.EndsAt,
            request.Stackable,
            ToInputs(request.Targets))));
    }

    [HttpDelete("{id:guid}")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<IActionResult> Delete(Guid id)
    {
        await promotionService.DeleteAsync(id);
        return NoContent();
    }

    private static PromotionResponse ToResponse(Promotion promotion) => new(
        promotion.Id,
        promotion.Name,
        promotion.DiscountType,
        promotion.Value,
        promotion.StartsAt,
        promotion.EndsAt,
        promotion.Stackable,
        promotion.Targets.Select(t => new PromotionTargetResponse(t.TargetType, t.TargetId)).ToList());

    private static IReadOnlyList<PromotionTargetInput> ToInputs(IReadOnlyList<PromotionTargetRequest>? targets)
        => targets?.Select(t => new PromotionTargetInput(t.TargetType, t.TargetId)).ToList()
            ?? [];

    private static bool ValidateTargets(IReadOnlyList<PromotionTargetRequest>? targets, out string error)
    {
        foreach (var target in targets ?? [])
        {
            if (!Enum.IsDefined(target.TargetType))
            {
                error = $"'{(int)target.TargetType}' is not a valid promotion target type.";
                return false;
            }

            if (target.TargetType != Domain.Enums.PromotionTargetType.All && target.TargetId is null)
            {
                error = "TargetId is required for scoped promotion targets.";
                return false;
            }
        }

        error = string.Empty;
        return true;
    }
}
