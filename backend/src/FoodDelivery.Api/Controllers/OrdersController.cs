using FoodDelivery.Application.Common.Models;
using FoodDelivery.Application.Delivery.Tracking;
using FoodDelivery.Application.Orders;
using FoodDelivery.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Customer")]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly ICheckoutFacade _checkout;
    private readonly ITrackingService _tracking;

    public OrdersController(IOrderService orderService, ICheckoutFacade checkout, ITrackingService tracking)
    {
        _orderService = orderService;
        _checkout = checkout;
        _tracking = tracking;
    }

    [HttpPost("quote")]
    public async Task<ActionResult<CheckoutQuoteDto>> Quote(CheckoutRequest request, CancellationToken cancellationToken) =>
        Ok(await _checkout.QuoteAsync(request, cancellationToken));

    [HttpPost("checkout")]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<OrderDetailsDto>> Checkout(CheckoutRequest request, CancellationToken cancellationToken)
    {
        var order = await _checkout.PlaceOrderAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderSummaryDto>>> GetMine(
        [FromQuery] OrderStatus? status,
        [FromQuery] PageRequest page,
        CancellationToken cancellationToken) =>
        Ok(await _orderService.GetMyOrdersAsync(status, page, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDetailsDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await _orderService.GetMyOrderAsync(id, cancellationToken));

    [HttpGet("{id:guid}/tracking")]
    public async Task<ActionResult<OrderTrackingDto>> GetTracking(Guid id, CancellationToken cancellationToken) =>
        Ok(await _tracking.GetForCustomerAsync(id, cancellationToken));

    [HttpPost("{id:guid}/reorder")]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<OrderDetailsDto>> Reorder(Guid id, ReorderRequest request, CancellationToken cancellationToken)
    {
        var order = await _checkout.ReorderAsync(id, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<OrderDetailsDto>> Cancel(Guid id, CancellationToken cancellationToken) =>
        Ok(await _orderService.CancelMyOrderAsync(id, cancellationToken));
}
