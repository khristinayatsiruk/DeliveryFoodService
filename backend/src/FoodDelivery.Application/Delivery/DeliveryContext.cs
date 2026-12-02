using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Delivery;

public sealed record DeliveryContext(Restaurant Restaurant, GeoPoint? Destination)
{
    public double DistanceKm => Destination is { } destination ? Restaurant.Location.DistanceKmTo(destination) : 0;
}

public sealed record DeliveryQuote(decimal Fee, TimeSpan EstimatedTime);
