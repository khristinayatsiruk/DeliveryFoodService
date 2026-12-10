using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Common.Abstractions;

public interface ICourierRepository
{
    Task<Courier?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Courier?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<Courier>> GetAvailableAsync(CancellationToken cancellationToken = default);
    void Add(Courier courier);
    void AddTrackingPoint(DeliveryTrackingPoint point);
}
