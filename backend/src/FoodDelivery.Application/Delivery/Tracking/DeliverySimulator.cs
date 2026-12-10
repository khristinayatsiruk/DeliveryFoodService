using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Delivery.Tracking;

public interface IDeliverySimulator
{
    Task<int> TickAsync(TimeSpan elapsed, CancellationToken cancellationToken = default);
}

public sealed class DeliverySimulator : IDeliverySimulator
{
    private readonly IActiveDeliveryRegistry _registry;
    private readonly ICourierTrackingService _tracking;

    public DeliverySimulator(IActiveDeliveryRegistry registry, ICourierTrackingService tracking)
    {
        _registry = registry;
        _tracking = tracking;
    }

    public async Task<int> TickAsync(TimeSpan elapsed, CancellationToken cancellationToken = default)
    {
        var moved = 0;
        foreach (var delivery in _registry.All().Where(d => d.Simulated && !d.HasArrived))
        {
            var position = delivery.Advance(elapsed);
            await _tracking.RecordLocationAsync(delivery, position, cancellationToken);
            moved++;
        }

        return moved;
    }
}
