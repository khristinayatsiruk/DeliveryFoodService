using FoodDelivery.Application.Common.Models;
using FoodDelivery.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodDelivery.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<NotificationDto>>> Get([FromQuery] bool unreadOnly, [FromQuery] PageRequest page, CancellationToken cancellationToken) =>
        Ok(await _notifications.GetAsync(unreadOnly, page, cancellationToken));

    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> CountUnread(CancellationToken cancellationToken) =>
        Ok(await _notifications.CountUnreadAsync(cancellationToken));

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult<NotificationDto>> MarkRead(Guid id, CancellationToken cancellationToken) =>
        Ok(await _notifications.MarkReadAsync(id, cancellationToken));

    [HttpPost("read-all")]
    public async Task<ActionResult<int>> MarkAllRead(CancellationToken cancellationToken) =>
        Ok(await _notifications.MarkAllReadAsync(cancellationToken));
}
