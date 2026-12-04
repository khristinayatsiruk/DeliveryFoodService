using FoodDelivery.Application.Notifications;
using Microsoft.AspNetCore.SignalR;

namespace FoodDelivery.Api.Hubs;

public sealed class SignalRNotifier : INotifier
{
    private readonly IHubContext<NotificationsHub> _hub;

    public SignalRNotifier(IHubContext<NotificationsHub> hub)
    {
        _hub = hub;
    }

    public Task SendNotificationAsync(Guid userId, NotificationDto notification, CancellationToken cancellationToken = default) =>
        _hub.Clients.User(userId.ToString()).SendAsync(NotificationsHub.NotificationMethod, notification, cancellationToken);

    public Task SendOrderStatusAsync(Guid userId, OrderStatusPush update, CancellationToken cancellationToken = default) =>
        _hub.Clients.User(userId.ToString()).SendAsync(NotificationsHub.OrderStatusMethod, update, cancellationToken);
}
