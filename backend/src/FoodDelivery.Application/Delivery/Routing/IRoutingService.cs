using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Delivery.Routing;

public sealed record RoutePlan(IReadOnlyList<GeoPoint> Points, double DistanceKm, TimeSpan Duration);

public interface IRoutingService
{
    RoutePlan BuildRoute(GeoPoint from, GeoPoint to, VehicleType vehicle);
}
