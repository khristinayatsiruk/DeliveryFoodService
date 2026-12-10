using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Delivery.Routing;
using FoodDelivery.Application.Orders;
using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using Microsoft.Extensions.Options;

namespace FoodDelivery.Application.Delivery.Tracking;

public interface IDispatchService
{
    Task<OrderDetailsDto> DispatchAsync(Guid orderId, Guid? courierId, CancellationToken cancellationToken = default);
    Task<int> RestoreActiveDeliveriesAsync(CancellationToken cancellationToken = default);
}

public sealed class DispatchService : IDispatchService
{
    private readonly IOrderRepository _orders;
    private readonly IOrderQueries _queries;
    private readonly ICourierRepository _couriers;
    private readonly IRestaurantRepository _restaurants;
    private readonly ITrackingQueries _tracking;
    private readonly IRoutingService _routing;
    private readonly IActiveDeliveryRegistry _registry;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TrackingOptions _options;

    public DispatchService(
        IOrderRepository orders,
        IOrderQueries queries,
        ICourierRepository couriers,
        IRestaurantRepository restaurants,
        ITrackingQueries tracking,
        IRoutingService routing,
        IActiveDeliveryRegistry registry,
        IUnitOfWork unitOfWork,
        IOptions<TrackingOptions> options)
    {
        _orders = orders;
        _queries = queries;
        _couriers = couriers;
        _restaurants = restaurants;
        _tracking = tracking;
        _routing = routing;
        _registry = registry;
        _unitOfWork = unitOfWork;
        _options = options.Value;
    }

    public async Task<OrderDetailsDto> DispatchAsync(Guid orderId, Guid? courierId, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetForUpdateAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("Order not found.");

        if (order.DeliveryType == DeliveryType.Pickup)
        {
            throw new BadRequestException("Pickup orders are not delivered by a courier.");
        }

        if (order.DeliveryLocation is not { } destination)
        {
            throw new BadRequestException("Order has no delivery coordinates.");
        }

        var restaurant = await _restaurants.GetByIdAsync(order.RestaurantId, cancellationToken)
            ?? throw new NotFoundException("Restaurant not found.");

        var courier = courierId is { } id
            ? await _couriers.GetAsync(id, cancellationToken) ?? throw new NotFoundException("Courier not found.")
            : await PickNearestAsync(restaurant.Location, cancellationToken);

        if (!courier.IsAvailable || _registry.FindByCourier(courier.Id) is not null)
        {
            throw new ConflictException("Courier is busy with another delivery.");
        }

        order.StartDelivery(courier.Id);

        var route = _routing.BuildRoute(restaurant.Location, destination, courier.Vehicle);
        var delivery = new ActiveDelivery(order.Id, courier.Id, order.CustomerId, route,
            _options.EffectiveSpeedKmh(courier.Vehicle), _options.SimulationEnabled);

        courier.IsAvailable = false;
        courier.CurrentLatitude = restaurant.Latitude;
        courier.CurrentLongitude = restaurant.Longitude;
        order.EstimatedDeliveryAt = DateTime.UtcNow.Add(delivery.RemainingTime);
        _couriers.AddTrackingPoint(new DeliveryTrackingPoint
        {
            OrderId = order.Id,
            CourierId = courier.Id,
            Latitude = restaurant.Latitude,
            Longitude = restaurant.Longitude
        });

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _registry.Register(delivery);

        return await _queries.GetDetailsAsync(order.Id, cancellationToken)
            ?? throw new NotFoundException("Order not found.");
    }

    public async Task<int> RestoreActiveDeliveriesAsync(CancellationToken cancellationToken = default)
    {
        var restored = 0;
        foreach (var orderId in await _tracking.GetDeliveringOrderIdsAsync(cancellationToken))
        {
            if (_registry.Contains(orderId))
            {
                continue;
            }

            var snapshot = await _tracking.GetSnapshotAsync(orderId, cancellationToken);
            if (snapshot?.Courier is not { } courierDto || snapshot.DeliveryLatitude is not { } lat || snapshot.DeliveryLongitude is not { } lng)
            {
                continue;
            }

            var courier = await _couriers.GetAsync(courierDto.Id, cancellationToken);
            if (courier is null)
            {
                continue;
            }

            var start = courier.CurrentLatitude is { } cLat && courier.CurrentLongitude is { } cLng
                ? new GeoPoint(cLat, cLng)
                : new GeoPoint(snapshot.RestaurantLatitude, snapshot.RestaurantLongitude);

            var destination = new GeoPoint(lat, lng);
            if (start.DistanceKmTo(destination) < _options.ArrivalThresholdKm)
            {
                start = new GeoPoint(snapshot.RestaurantLatitude, snapshot.RestaurantLongitude);
            }

            var route = _routing.BuildRoute(start, destination, courier.Vehicle);
            _registry.Register(new ActiveDelivery(orderId, courier.Id, snapshot.CustomerId, route,
                _options.EffectiveSpeedKmh(courier.Vehicle), _options.SimulationEnabled));
            restored++;
        }

        return restored;
    }

    private async Task<Courier> PickNearestAsync(GeoPoint restaurant, CancellationToken cancellationToken)
    {
        var available = (await _couriers.GetAvailableAsync(cancellationToken))
            .Where(c => _registry.FindByCourier(c.Id) is null)
            .ToList();

        return available
            .OrderBy(c => c.CurrentLatitude is { } lat && c.CurrentLongitude is { } lng
                ? new GeoPoint(lat, lng).DistanceKmTo(restaurant)
                : double.MaxValue)
            .FirstOrDefault()
            ?? throw new ConflictException("No couriers are available right now.");
    }
}
