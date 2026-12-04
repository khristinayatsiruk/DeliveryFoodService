using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Notifications;

public interface INotificationSender
{
    Task<Notification> SendAsync(Guid userId, NotificationType type, string message, Guid? orderId = null, CancellationToken cancellationToken = default);
}

public sealed class NotificationSender : INotificationSender
{
    private readonly INotificationRepository _notifications;
    private readonly INotifier _notifier;

    public NotificationSender(INotificationRepository notifications, INotifier notifier)
    {
        _notifications = notifications;
        _notifier = notifier;
    }

    public async Task<Notification> SendAsync(Guid userId, NotificationType type, string message, Guid? orderId = null, CancellationToken cancellationToken = default)
    {
        var notification = new Notification
        {
            UserId = userId,
            OrderId = orderId,
            Type = type,
            Message = message
        };

        _notifications.Add(notification);
        await _notifier.SendNotificationAsync(userId, NotificationDto.From(notification), cancellationToken);
        return notification;
    }
}
