namespace FoodDelivery.Application.Pricing;

public sealed class BasePriceCalculator : IPriceCalculator
{
    public PriceBreakdown Calculate(PriceContext context) =>
        new(context.Subtotal, context.DeliveryFee, 0m, 0m, Array.Empty<PriceAdjustment>());
}
