using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Notifications;
using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using Microsoft.Extensions.Options;

namespace FoodDelivery.Application.Delivery.Tracking;

public interface ICourierTrackingService
{
    Task RecordLocationAsync(ActiveDelivery delivery, GeoPoint position, CancellationToken cancellationToken = default);
    Task CompleteAsync(ActiveDelivery delivery, CancellationToken cancellationToken = default);
}

public sealed class CourierTrackingService : ICourierTrackingService
{
    private readonly ICourierRepository _couriers;
    private readonly IOrderRepository _orders;
    private readonly INotifier _notifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TrackingOptions _options;

    public CourierTrackingService(
        ICourierRepository couriers,
        IOrderRepository orders,
        INotifier notifier,
        IUnitOfWork unitOfWork,
        IOptions<TrackingOptions> options)
    {
        _couriers = couriers;
        _orders = orders;
        _notifier = notifier;
        _unitOfWork = unitOfWork;
        _options = options.Value;
    }

    public async Task RecordLocationAsync(ActiveDelivery delivery, GeoPoint position, CancellationToken cancellationToken = default)
    {
        var courier = await _couriers.GetAsync(delivery.CourierId, cancellationToken);
        if (courier is null)
        {
            return;
        }

        var now = DateTime.UtcNow;
        courier.CurrentLatitude = position.Latitude;
        courier.CurrentLongitude = position.Longitude;
        _couriers.AddTrackingPoint(new DeliveryTrackingPoint
        {
            OrderId = delivery.OrderId,
            CourierId = delivery.CourierId,
            Latitude = position.Latitude,
            Longitude = position.Longitude,
            RecordedAt = now
        });

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifier.SendCourierLocationAsync(delivery.CustomerId, new CourierLocationPush(
            delivery.OrderId,
            delivery.CourierId,
            position.Latitude,
            position.Longitude,
            Math.Round(delivery.ProgressRatio, 4),
            Math.Round(delivery.RemainingKm, 3),
            now.Add(delivery.RemainingTime),
            now), cancellationToken);

        if (delivery.RemainingKm <= _options.ArrivalThresholdKm)
        {
            await CompleteAsync(delivery, cancellationToken);
        }
    }

    public async Task CompleteAsync(ActiveDelivery delivery, CancellationToken cancellationToken = default)
    {
        delivery.Finish();
        var order = await _orders.GetForUpdateAsync(delivery.OrderId, cancellationToken);
        if (order is { Status: OrderStatus.Delivering })
        {
            order.MarkDelivered();
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
