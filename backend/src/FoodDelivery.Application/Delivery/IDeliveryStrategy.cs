using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Delivery;

public interface IDeliveryStrategy
{
    DeliveryType Type { get; }
    decimal CalculateFee(DeliveryContext context);
    TimeSpan EstimateTime(DeliveryContext context);
}

public static class DeliveryStrategyExtensions
{
    public static DeliveryQuote Quote(this IDeliveryStrategy strategy, DeliveryContext context) =>
        new(strategy.CalculateFee(context), strategy.EstimateTime(context));
}
