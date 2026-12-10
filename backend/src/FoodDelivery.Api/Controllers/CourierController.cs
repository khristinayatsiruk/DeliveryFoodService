using FoodDelivery.Application.Delivery.Couriers;
using FoodDelivery.Application.Delivery.Tracking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Courier")]
[Route("api/courier")]
public sealed class CourierController : ControllerBase
{
    private readonly ITrackingService _tracking;

    public CourierController(ITrackingService tracking)
    {
        _tracking = tracking;
    }

    [HttpGet("active")]
    public async Task<ActionResult<CourierActiveDeliveryDto?>> GetActive(CancellationToken cancellationToken) =>
        Ok(await _tracking.GetCourierActiveAsync(cancellationToken));

    [HttpPost("location")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReportLocation(CourierLocationRequest request, CancellationToken cancellationToken)
    {
        await _tracking.ReportCourierLocationAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("orders/{orderId:guid}/delivered")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkDelivered(Guid orderId, CancellationToken cancellationToken)
    {
        await _tracking.CompleteCourierDeliveryAsync(orderId, cancellationToken);
        return NoContent();
    }
}
