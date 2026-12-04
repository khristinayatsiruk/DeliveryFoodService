using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Common.Abstractions;

public interface INotificationRepository
{
    Task<Notification?> GetAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
    Task<List<Notification>> GetUnreadAsync(Guid userId, CancellationToken cancellationToken = default);
    void Add(Notification notification);
}
