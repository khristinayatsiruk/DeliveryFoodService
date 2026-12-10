using FoodDelivery.Application.Common.Models;
using FoodDelivery.Application.Delivery.Tracking;
using FoodDelivery.Application.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/orders")]
public sealed class AdminOrdersController : ControllerBase
{
    private readonly IAdminOrderService _adminOrders;
    private readonly IDispatchService _dispatch;
    private readonly ITrackingService _tracking;

    public AdminOrdersController(IAdminOrderService adminOrders, IDispatchService dispatch, ITrackingService tracking)
    {
        _adminOrders = adminOrders;
        _dispatch = dispatch;
        _tracking = tracking;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderSummaryDto>>> Search([FromQuery] OrderFilter filter, CancellationToken cancellationToken) =>
        Ok(await _adminOrders.SearchAsync(filter, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDetailsDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await _adminOrders.GetAsync(id, cancellationToken));

    [HttpPost("{id:guid}/status")]
    public async Task<ActionResult<OrderDetailsDto>> ChangeStatus(Guid id, ChangeOrderStatusRequest request, CancellationToken cancellationToken) =>
        Ok(await _adminOrders.ChangeStatusAsync(id, request.Action, cancellationToken));

    [HttpPost("{id:guid}/dispatch")]
    public async Task<ActionResult<OrderDetailsDto>> Dispatch(Guid id, DispatchRequest request, CancellationToken cancellationToken) =>
        Ok(await _dispatch.DispatchAsync(id, request.CourierId, cancellationToken));

    [HttpGet("{id:guid}/tracking")]
    public async Task<ActionResult<OrderTrackingDto>> GetTracking(Guid id, CancellationToken cancellationToken) =>
        Ok(await _tracking.GetForAdminAsync(id, cancellationToken));
}
