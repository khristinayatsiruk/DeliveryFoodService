using FoodDelivery.Application.Delivery.Tracking;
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

    public Task SendCourierLocationAsync(Guid customerId, CourierLocationPush location, CancellationToken cancellationToken = default) =>
        Task.WhenAll(
            _hub.Clients.User(customerId.ToString()).SendAsync(NotificationsHub.CourierLocationMethod, location, cancellationToken),
            _hub.Clients.Group(NotificationsHub.AdminsGroup).SendAsync(NotificationsHub.CourierLocationMethod, location, cancellationToken));
}
