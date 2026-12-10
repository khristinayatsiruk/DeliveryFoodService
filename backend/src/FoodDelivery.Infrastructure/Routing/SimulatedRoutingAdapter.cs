using FoodDelivery.Application.Delivery.Routing;
using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Infrastructure.Routing;

public sealed class SimulatedRoutingAdapter : IRoutingService
{
    private readonly RouteSimulator _simulator;

    public SimulatedRoutingAdapter(RouteSimulator simulator)
    {
        _simulator = simulator;
    }

    public RoutePlan BuildRoute(GeoPoint from, GeoPoint to, VehicleType vehicle)
    {
        var response = _simulator.Simulate(new SimulatedRouteRequest(
            new[] { from.Longitude, from.Latitude },
            new[] { to.Longitude, to.Latitude },
            ToProfile(vehicle)));

        if (response.Status != "Ok" || response.Geometry.Length < 2)
        {
            return new RoutePlan(new[] { from, to }, from.DistanceKmTo(to), TimeSpan.Zero);
        }

        var points = response.Geometry.Select(c => new GeoPoint(c[1], c[0])).ToList();
        return new RoutePlan(points, response.DistanceMeters / 1000d, TimeSpan.FromSeconds(response.DurationSeconds));
    }

    private static string ToProfile(VehicleType vehicle) => vehicle switch
    {
        VehicleType.Bicycle => "cycling",
        VehicleType.Scooter => "scooter",
        _ => "driving"
    };
}
