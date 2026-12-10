using FoodDelivery.Application.Delivery.Couriers;

namespace FoodDelivery.Application.Delivery.Tracking;

public interface ITrackingQueries
{
    Task<TrackingSnapshot?> GetSnapshotAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CourierDto>> GetCouriersAsync(CancellationToken cancellationToken = default);
    Task<CourierDto?> GetCourierAsync(Guid courierId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetDeliveringOrderIdsAsync(CancellationToken cancellationToken = default);
}
