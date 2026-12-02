namespace FoodDelivery.Application.Pricing;

public interface IPriceCalculator
{
    PriceBreakdown Calculate(PriceContext context);
}
