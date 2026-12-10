using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Events;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Domain.Orders.Events;

namespace FoodDelivery.Application.Delivery.Tracking;

public sealed class CourierReleaseObserver : IOrderObserver
{
    private readonly ICourierRepository _couriers;
    private readonly IActiveDeliveryRegistry _registry;

    public CourierReleaseObserver(ICourierRepository couriers, IActiveDeliveryRegistry registry)
    {
        _couriers = couriers;
        _registry = registry;
    }

    public async Task OnStatusChangedAsync(OrderStatusChanged change, CancellationToken cancellationToken = default)
    {
        if (change.NewStatus is not (OrderStatus.Delivered or OrderStatus.Cancelled) || change.CourierId is not { } courierId)
        {
            return;
        }

        _registry.Remove(change.OrderId);

        var courier = await _couriers.GetAsync(courierId, cancellationToken);
        if (courier is not null && _registry.FindByCourier(courierId) is null)
        {
            courier.IsAvailable = true;
        }
    }
}
