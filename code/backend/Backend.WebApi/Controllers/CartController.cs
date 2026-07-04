using Backend.BusinessLogic.Carts;
using Backend.BusinessLogic.Sessions;
using Backend.WebApi.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace Backend.WebApi.Controllers;

// Carts work for both logged-in customers (X-Session-Token) and anonymous
// shoppers (X-Cart-Token, a client-generated GUID persisted e.g. in a cookie).
// Auth here is intentionally optional — see design/domain-model.md's Cart entity.
[ApiController]
[Route("api/cart")]
public class CartController(ICartService cartService, ISessionService sessionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CartResponse>> Get()
    {
        var (customerId, cartToken) = await ResolveIdentityAsync();
        var view = await cartService.GetOrCreateCartAsync(customerId, cartToken);
        return Ok(ToResponse(view));
    }

    [HttpPost("items")]
    public async Task<ActionResult<CartResponse>> AddItem(AddCartItemRequest request)
    {
        var (customerId, cartToken) = await ResolveIdentityAsync();
        var cart = await cartService.GetOrCreateCartAsync(customerId, cartToken);
        var view = await cartService.AddItemAsync(cart.Cart.Id, request.VariantId, request.Quantity);
        return Ok(ToResponse(view));
    }

    [HttpPut("items/{itemId:guid}")]
    public async Task<ActionResult<CartResponse>> UpdateItem(Guid itemId, UpdateCartItemRequest request)
    {
        var (customerId, cartToken) = await ResolveIdentityAsync();
        var cart = await cartService.GetOrCreateCartAsync(customerId, cartToken);
        var view = await cartService.UpdateItemQuantityAsync(cart.Cart.Id, itemId, request.Quantity);
        return Ok(ToResponse(view));
    }

    [HttpDelete("items/{itemId:guid}")]
    public async Task<ActionResult<CartResponse>> RemoveItem(Guid itemId)
    {
        var (customerId, cartToken) = await ResolveIdentityAsync();
        var cart = await cartService.GetOrCreateCartAsync(customerId, cartToken);
        var view = await cartService.RemoveItemAsync(cart.Cart.Id, itemId);
        return Ok(ToResponse(view));
    }

    private async Task<(Guid? CustomerId, Guid? CartToken)> ResolveIdentityAsync()
    {
        if (Request.Headers.TryGetValue("X-Session-Token", out var sessionHeader)
            && Guid.TryParse(sessionHeader, out var sessionToken))
        {
            var customerId = await sessionService.GetCustomerIdAsync(sessionToken);
            if (customerId is not null)
            {
                return (customerId, null);
            }
        }

        if (Request.Headers.TryGetValue("X-Cart-Token", out var cartHeader) && Guid.TryParse(cartHeader, out var cartToken))
        {
            return (null, cartToken);
        }

        return (null, null);
    }

    private static CartResponse ToResponse(CartView view) => new(
        view.Cart.Id,
        view.Cart.SessionToken,
        view.Items.Select(i => new CartItemResponse(i.Id, i.VariantId, i.Quantity)).ToList());
}
