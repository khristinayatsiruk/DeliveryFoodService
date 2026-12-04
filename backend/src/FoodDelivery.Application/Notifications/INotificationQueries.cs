using FoodDelivery.Application.Common.Models;

namespace FoodDelivery.Application.Notifications;

public interface INotificationQueries
{
    Task<PagedResult<NotificationDto>> GetAsync(Guid userId, bool unreadOnly, PageRequest page, CancellationToken cancellationToken = default);
    Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default);
}
