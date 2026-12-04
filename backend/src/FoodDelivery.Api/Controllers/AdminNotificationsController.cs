using FoodDelivery.Application.Notifications;
using FoodDelivery.Application.Statistics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public sealed class AdminNotificationsController : ControllerBase
{
    private readonly INotificationService _notifications;
    private readonly ILiveOrderMetrics _metrics;

    public AdminNotificationsController(INotificationService notifications, ILiveOrderMetrics metrics)
    {
        _notifications = notifications;
        _metrics = metrics;
    }

    [HttpPost("notifications/broadcast")]
    public async Task<ActionResult<object>> Broadcast(BroadcastRequest request, CancellationToken cancellationToken)
    {
        var recipients = await _notifications.BroadcastPromotionAsync(request.Message, cancellationToken);
        return Ok(new { recipients });
    }

    [HttpGet("metrics/live")]
    public ActionResult<LiveMetricsDto> GetLiveMetrics() => Ok(_metrics.Snapshot());
}
