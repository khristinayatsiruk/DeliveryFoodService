using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Delivery.Tracking;

public sealed class TrackingOptions
{
    public const string SectionName = "Tracking";

    public bool SimulationEnabled { get; init; } = true;
    public double TickSeconds { get; init; } = 2;
    public double SpeedMultiplier { get; init; } = 8;
    public double ArrivalThresholdKm { get; init; } = 0.03;

    public static double SpeedKmh(VehicleType vehicle) => vehicle switch
    {
        VehicleType.Bicycle => 15,
        VehicleType.Scooter => 25,
        _ => 30
    };

    public double EffectiveSpeedKmh(VehicleType vehicle) => SpeedKmh(vehicle) * Math.Max(1, SpeedMultiplier);
}
