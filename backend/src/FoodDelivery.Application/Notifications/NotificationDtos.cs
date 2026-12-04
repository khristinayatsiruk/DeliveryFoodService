using System.ComponentModel.DataAnnotations;
using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Notifications;

public sealed record NotificationDto(Guid Id, string Type, string Message, Guid? OrderId, bool IsRead, DateTime CreatedAt)
{
    public static NotificationDto From(Notification notification) => new(
        notification.Id,
        notification.Type.ToString(),
        notification.Message,
        notification.OrderId,
        notification.IsRead,
        notification.CreatedAt);
}

public sealed record OrderStatusPush(Guid OrderId, string Status, DateTime ChangedAt);

public sealed record BroadcastRequest([Required, StringLength(500, MinimumLength = 3)] string Message);
