using FoodDelivery.Application.Events;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Domain.Orders.Events;

namespace FoodDelivery.Application.Notifications;

public sealed class NotificationObserver : IOrderObserver
{
    private readonly INotificationSender _sender;
    private readonly INotifier _notifier;

    public NotificationObserver(INotificationSender sender, INotifier notifier)
    {
        _sender = sender;
        _notifier = notifier;
    }

    public async Task OnStatusChangedAsync(OrderStatusChanged change, CancellationToken cancellationToken = default)
    {
        await _notifier.SendOrderStatusAsync(
            change.CustomerId,
            new OrderStatusPush(change.OrderId, change.NewStatus.ToString(), change.OccurredAt),
            cancellationToken);

        await _sender.SendAsync(
            change.CustomerId,
            NotificationType.OrderStatus,
            BuildMessage(change),
            change.OrderId,
            cancellationToken);
    }

    public static string BuildMessage(OrderStatusChanged change)
    {
        var number = change.OrderId.ToString("N")[..8].ToUpperInvariant();
        return change.NewStatus switch
        {
            OrderStatus.Created => $"Замовлення №{number} оформлено. Очікуємо підтвердження закладу.",
            OrderStatus.Accepted => $"Заклад прийняв замовлення №{number}.",
            OrderStatus.Preparing => $"Замовлення №{number} готується.",
            OrderStatus.Delivering => $"Кур'єр забрав замовлення №{number} і прямує до вас.",
            OrderStatus.Delivered => $"Замовлення №{number} виконано. Смачного!",
            OrderStatus.Cancelled => $"Замовлення №{number} скасовано.",
            _ => $"Статус замовлення №{number}: {change.NewStatus}."
        };
    }
}
