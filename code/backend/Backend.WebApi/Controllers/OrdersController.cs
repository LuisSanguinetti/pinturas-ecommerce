using Backend.BusinessLogic.Orders;
using Backend.Domain.Entities;
using Backend.WebApi.Contracts;
using Backend.WebApi.Filters;
using Microsoft.AspNetCore.Mvc;

namespace Backend.WebApi.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpPost("checkout")]
    [AuthorizeSession]
    public async Task<ActionResult<OrderResponse>> Checkout(CheckoutRequest request)
    {
        var customerId = GetCustomerId();
        var info = new CheckoutInfo(
            request.DeliveryMethod, request.ContactPhone, request.ShippingAddress, request.ShippingCity, request.Notes);
        var order = await orderService.CheckoutAsync(customerId, request.CartId, info);
        return CreatedAtAction(nameof(GetById), new { orderId = order.Id }, ToResponse(order));
    }

    [HttpGet("mine")]
    [AuthorizeSession]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> ListMine()
    {
        var customerId = GetCustomerId();
        var list = await orderService.ListByCustomerAsync(customerId);
        return Ok(list.Select(ToResponse));
    }

    // Admin: paginated list of all orders, newest first.
    [HttpGet]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<PagedResponse<OrderResponse>>> ListAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await orderService.ListAllAsync(page, pageSize);
        return Ok(new PagedResponse<OrderResponse>(
            result.Items.Select(ToResponse).ToList(), result.Page, result.PageSize, result.Total));
    }

    [HttpGet("{orderId:guid}")]
    [AuthorizeSession]
    public async Task<ActionResult<OrderResponse>> GetById(Guid orderId)
    {
        var order = await orderService.GetByIdAsync(orderId);
        var customerId = GetCustomerId();
        if (order.CustomerId != customerId)
        {
            return Forbid();
        }

        return Ok(ToResponse(order));
    }

    [HttpGet("{orderId:guid}/items")]
    [AuthorizeSession]
    public async Task<ActionResult<IReadOnlyList<OrderItemResponse>>> ListItems(Guid orderId)
    {
        var order = await orderService.GetByIdAsync(orderId);
        var customerId = GetCustomerId();
        if (order.CustomerId != customerId)
        {
            return Forbid();
        }

        var items = await orderService.ListItemsAsync(orderId);
        return Ok(items.Select(i => new OrderItemResponse(i.Id, i.VariantId, i.Quantity, i.UnitPriceAtPurchase)));
    }

    // Stand-in for the real Mercado Pago/dLocal webhook (see PendingPaymentGatewayService) —
    // gated to admins until the actual provider callback integration is wired in.
    [HttpPost("{orderId:guid}/confirm-payment")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<OrderResponse>> ConfirmPayment(Guid orderId, ConfirmPaymentRequest request)
        => Ok(ToResponse(await orderService.ConfirmPaymentAsync(orderId, request.Approved)));

    [HttpPut("{orderId:guid}/status")]
    [ServiceFilter(typeof(AdminAuthFilter))]
    public async Task<ActionResult<OrderResponse>> UpdateStatus(Guid orderId, UpdateOrderStatusRequest request)
        => Ok(ToResponse(await orderService.UpdateStatusAsync(orderId, request.Status)));

    private Guid GetCustomerId() => (Guid)HttpContext.Items[SessionAuthFilter.CustomerIdItemKey]!;

    private static OrderResponse ToResponse(Order order)
        => new(order.Id, order.CustomerId, order.Status, order.Subtotal, order.Discount, order.TaxTotal, order.Total,
            order.PlacedAt, order.DeliveryMethod, order.ContactPhone, order.ShippingAddress, order.ShippingCity, order.Notes);
}
