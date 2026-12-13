using FoodDelivery.Application.Delivery.Routing;
using FoodDelivery.Application.Delivery.Tracking;
using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Infrastructure.Routing;
using FoodDelivery.Tests.Support;

namespace FoodDelivery.Tests.Patterns;

public class RoutingAndTrackingTests
{
    private readonly IRoutingService _routing = new SimulatedRoutingAdapter(new RouteSimulator());

    [Fact]
    public void Adapter_ConvertsSimulatorResponseToRoutePlan()
    {
        var plan = _routing.BuildRoute(TestData.RynokSquare, TestData.NearbyAddress, VehicleType.Scooter);

        Assert.True(plan.Points.Count > 2);
        Assert.Equal(TestData.RynokSquare.Latitude, plan.Points[0].Latitude, 6);
        Assert.Equal(TestData.NearbyAddress.Longitude, plan.Points[^1].Longitude, 6);
        Assert.True(plan.DistanceKm >= TestData.RynokSquare.DistanceKmTo(TestData.NearbyAddress));
        Assert.True(plan.Duration > TimeSpan.Zero);
    }

    [Fact]
    public void Adapter_CarIsFasterThanBicycleOnSameRoute()
    {
        var bicycle = _routing.BuildRoute(TestData.RynokSquare, TestData.NearbyAddress, VehicleType.Bicycle);
        var car = _routing.BuildRoute(TestData.RynokSquare, TestData.NearbyAddress, VehicleType.Car);

        Assert.Equal(bicycle.DistanceKm, car.DistanceKm, 3);
        Assert.True(car.Duration < bicycle.Duration);
    }

    [Fact]
    public void Simulator_ReportsUnknownProfile()
    {
        var response = new RouteSimulator().Simulate(new SimulatedRouteRequest(new[] { 24.0, 49.8 }, new[] { 24.1, 49.9 }, "flying"));

        Assert.Equal("UnknownProfile", response.Status);
    }

    private static ActiveDelivery StraightDelivery(double speedKmh = 10)
    {
        var start = new GeoPoint(49.84, 24.03);
        var middle = new GeoPoint(49.849, 24.03);
        var end = new GeoPoint(49.858, 24.03);
        return new ActiveDelivery(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new RoutePlan(new[] { start, middle, end }, 2, TimeSpan.Zero), speedKmh, true);
    }

    [Fact]
    public void ActiveDelivery_AdvancesAlongRouteBySpeed()
    {
        var delivery = StraightDelivery();

        var position = delivery.Advance(TimeSpan.FromMinutes(3));

        Assert.Equal(0.5, delivery.ProgressKm, 6);
        Assert.InRange(position.Latitude, 49.8444, 49.8446);
        Assert.InRange(delivery.ProgressRatio, 0.24, 0.26);
        Assert.False(delivery.HasArrived);
    }

    [Fact]
    public void ActiveDelivery_NeverOvershootsDestination()
    {
        var delivery = StraightDelivery();

        var position = delivery.Advance(TimeSpan.FromHours(5));

        Assert.True(delivery.HasArrived);
        Assert.Equal(1, delivery.ProgressRatio);
        Assert.Equal(TimeSpan.Zero, delivery.RemainingTime);
        Assert.Equal(49.858, position.Latitude, 6);
    }

    [Fact]
    public void ActiveDelivery_SnapToSwitchesToManualAndNeverGoesBack()
    {
        var delivery = StraightDelivery();
        delivery.Advance(TimeSpan.FromMinutes(9));
        var before = delivery.ProgressKm;

        delivery.SnapTo(new GeoPoint(49.84, 24.03));

        Assert.False(delivery.Simulated);
        Assert.Equal(before, delivery.ProgressKm);

        delivery.SnapTo(new GeoPoint(49.858, 24.03));
        Assert.True(delivery.HasArrived);
    }

    [Fact]
    public void ActiveDelivery_RequiresAtLeastTwoPoints()
    {
        var plan = new RoutePlan(new[] { TestData.RynokSquare }, 0, TimeSpan.Zero);

        Assert.Throws<ArgumentException>(() => new ActiveDelivery(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), plan, 20, true));
    }

    [Fact]
    public void Registry_FindsDeliveriesByOrderAndCourier()
    {
        var registry = new ActiveDeliveryRegistry();
        var delivery = StraightDelivery();

        registry.Register(delivery);

        Assert.Same(delivery, registry.Find(delivery.OrderId));
        Assert.Same(delivery, registry.FindByCourier(delivery.CourierId));
        Assert.True(registry.Remove(delivery.OrderId));
        Assert.Empty(registry.All());
    }

    [Theory]
    [InlineData(VehicleType.Bicycle, 120)]
    [InlineData(VehicleType.Scooter, 200)]
    [InlineData(VehicleType.Car, 240)]
    public void TrackingOptions_ScaleVehicleSpeed(VehicleType vehicle, double expected)
    {
        var options = new TrackingOptions { SpeedMultiplier = 8 };

        Assert.Equal(expected, options.EffectiveSpeedKmh(vehicle));
    }
}
