using FoodDelivery.Application.Delivery.Tracking;

namespace FoodDelivery.Application.Notifications;

public interface INotifier
{
    Task SendNotificationAsync(Guid userId, NotificationDto notification, CancellationToken cancellationToken = default);
    Task SendOrderStatusAsync(Guid userId, OrderStatusPush update, CancellationToken cancellationToken = default);
    Task SendCourierLocationAsync(Guid customerId, CourierLocationPush location, CancellationToken cancellationToken = default);
}
