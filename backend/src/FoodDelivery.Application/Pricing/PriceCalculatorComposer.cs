namespace FoodDelivery.Application.Pricing;

public static class PriceCalculatorComposer
{
    public static IPriceCalculator Compose() =>
        new BonusRedemptionDecorator(
            new PremiumFreeDeliveryDecorator(
                new RegularCustomerDiscountDecorator(
                    new BasePriceCalculator())));
}
