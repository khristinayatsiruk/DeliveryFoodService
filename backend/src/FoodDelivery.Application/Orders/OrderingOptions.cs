namespace FoodDelivery.Application.Orders;

public sealed class OrderingOptions
{
    public const string SectionName = "Ordering";

    public double MaxDeliveryDistanceKm { get; init; } = 15;
}
