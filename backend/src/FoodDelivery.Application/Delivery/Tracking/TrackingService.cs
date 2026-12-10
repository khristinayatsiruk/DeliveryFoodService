using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Delivery.Couriers;
using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Delivery.Tracking;

public interface ITrackingService
{
    Task<OrderTrackingDto> GetForCustomerAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<OrderTrackingDto> GetForAdminAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<CourierActiveDeliveryDto?> GetCourierActiveAsync(CancellationToken cancellationToken = default);
    Task ReportCourierLocationAsync(CourierLocationRequest request, CancellationToken cancellationToken = default);
    Task CompleteCourierDeliveryAsync(Guid orderId, CancellationToken cancellationToken = default);
}

public sealed class TrackingService : ITrackingService
{
    private readonly ITrackingQueries _queries;
    private readonly IActiveDeliveryRegistry _registry;
    private readonly ICourierRepository _couriers;
    private readonly ICourierTrackingService _tracking;
    private readonly IOrderRepository _orders;
    private readonly IUserRepository _users;
    private readonly ICurrentUser _currentUser;

    public TrackingService(
        ITrackingQueries queries,
        IActiveDeliveryRegistry registry,
        ICourierRepository couriers,
        ICourierTrackingService tracking,
        IOrderRepository orders,
        IUserRepository users,
        ICurrentUser currentUser)
    {
        _queries = queries;
        _registry = registry;
        _couriers = couriers;
        _tracking = tracking;
        _orders = orders;
        _users = users;
        _currentUser = currentUser;
    }

    public async Task<OrderTrackingDto> GetForCustomerAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var snapshot = await _queries.GetSnapshotAsync(orderId, cancellationToken);
        if (snapshot is null || snapshot.CustomerId != _currentUser.Id)
        {
            throw new NotFoundException("Order not found.");
        }

        return Build(snapshot);
    }

    public async Task<OrderTrackingDto> GetForAdminAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var snapshot = await _queries.GetSnapshotAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("Order not found.");
        return Build(snapshot);
    }

    public async Task<CourierActiveDeliveryDto?> GetCourierActiveAsync(CancellationToken cancellationToken = default)
    {
        var courier = await CurrentCourierAsync(cancellationToken);
        if (_registry.FindByCourier(courier.Id) is not { } delivery)
        {
            return null;
        }

        var order = await _orders.GetForUpdateAsync(delivery.OrderId, cancellationToken)
            ?? throw new NotFoundException("Order not found.");
        var snapshot = await _queries.GetSnapshotAsync(order.Id, cancellationToken);
        var customer = await _users.GetByIdAsync(order.CustomerId, cancellationToken);

        return new CourierActiveDeliveryDto(
            order.Id,
            snapshot?.RestaurantName ?? string.Empty,
            order.DeliveryAddress,
            customer?.FullName ?? string.Empty,
            customer?.Phone,
            order.PaymentType.ToString(),
            order.Total,
            Math.Round(delivery.RemainingKm, 3),
            delivery.Simulated);
    }

    public async Task ReportCourierLocationAsync(CourierLocationRequest request, CancellationToken cancellationToken = default)
    {
        var courier = await CurrentCourierAsync(cancellationToken);
        var delivery = _registry.FindByCourier(courier.Id)
            ?? throw new ConflictException("Courier has no active delivery.");

        var position = new GeoPoint(request.Latitude, request.Longitude);
        delivery.SnapTo(position);
        await _tracking.RecordLocationAsync(delivery, position, cancellationToken);
    }

    public async Task CompleteCourierDeliveryAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var courier = await CurrentCourierAsync(cancellationToken);
        var delivery = _registry.Find(orderId);
        if (delivery is null || delivery.CourierId != courier.Id)
        {
            throw new NotFoundException("Active delivery not found.");
        }

        await _tracking.CompleteAsync(delivery, cancellationToken);
    }

    private OrderTrackingDto Build(TrackingSnapshot snapshot)
    {
        var restaurant = new TrackingPlaceDto(snapshot.RestaurantName, snapshot.RestaurantLatitude, snapshot.RestaurantLongitude);
        var destination = snapshot.DeliveryLatitude is { } lat && snapshot.DeliveryLongitude is { } lng
            ? new TrackingPlaceDto(snapshot.DeliveryAddress ?? string.Empty, lat, lng)
            : null;

        var live = _registry.Find(snapshot.OrderId);
        if (live is not null)
        {
            var position = live.CurrentPosition;
            var courier = snapshot.Courier is { } c ? c with { Latitude = position.Latitude, Longitude = position.Longitude } : null;
            return new OrderTrackingDto(
                snapshot.OrderId,
                snapshot.Status,
                snapshot.DeliveryType,
                restaurant,
                destination,
                courier,
                live.Route.Select(p => new GeoPointDto(p.Latitude, p.Longitude)).ToList(),
                snapshot.Traveled,
                Math.Round(live.TotalKm, 3),
                Math.Round(live.RemainingKm, 3),
                Math.Round(live.ProgressRatio, 4),
                DateTime.UtcNow.Add(live.RemainingTime),
                true);
        }

        var delivered = snapshot.Status == nameof(OrderStatus.Delivered);
        var traveledKm = 0d;
        for (var i = 1; i < snapshot.Traveled.Count; i++)
        {
            var a = snapshot.Traveled[i - 1];
            var b = snapshot.Traveled[i];
            traveledKm += new GeoPoint(a.Latitude, a.Longitude).DistanceKmTo(new GeoPoint(b.Latitude, b.Longitude));
        }

        return new OrderTrackingDto(
            snapshot.OrderId,
            snapshot.Status,
            snapshot.DeliveryType,
            restaurant,
            destination,
            snapshot.Courier,
            snapshot.Traveled,
            snapshot.Traveled,
            snapshot.Traveled.Count > 1 ? Math.Round(traveledKm, 3) : null,
            delivered ? 0 : null,
            delivered && snapshot.Courier is not null ? 1 : 0,
            snapshot.EstimatedDeliveryAt,
            false);
    }

    private async Task<Domain.Entities.Courier> CurrentCourierAsync(CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException("Authentication is required.");
        }

        return await _couriers.GetByUserIdAsync(_currentUser.Id, cancellationToken)
            ?? throw new ForbiddenException("Courier profile not found.");
    }
}
