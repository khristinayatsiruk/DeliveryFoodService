using FoodDelivery.Application.Pricing;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Tests.Patterns;

public class PriceDecoratorTests
{
    private readonly IPriceCalculator _calculator = PriceCalculatorComposer.Compose();

    [Fact]
    public void Standard_PaysFullPrice()
    {
        var price = _calculator.Calculate(new PriceContext(400, 55, LoyaltyCardType.Standard, 0, 0));

        Assert.Equal(455, price.Total);
        Assert.Empty(price.Adjustments);
    }

    [Fact]
    public void Regular_GetsFivePercentOffDishes()
    {
        var price = _calculator.Calculate(new PriceContext(400, 55, LoyaltyCardType.Regular, 0, 0));

        Assert.Equal(20, price.Discount);
        Assert.Equal(435, price.Total);
        Assert.Equal("REGULAR_DISCOUNT", Assert.Single(price.Adjustments).Code);
    }

    [Fact]
    public void Premium_GetsDiscountAndFreeDelivery()
    {
        var price = _calculator.Calculate(new PriceContext(400, 55, LoyaltyCardType.Premium, 0, 0));

        Assert.Equal(0, price.DeliveryFee);
        Assert.Equal(380, price.Total);
        Assert.Equal(new[] { "REGULAR_DISCOUNT", "PREMIUM_FREE_DELIVERY" }, price.Adjustments.Select(a => a.Code));
    }

    [Fact]
    public void Bonus_IsLimitedToHalfOfTotalAndBalance()
    {
        var limitedByTotal = _calculator.Calculate(new PriceContext(200, 0, LoyaltyCardType.Standard, 1000, 1000));
        var limitedByBalance = _calculator.Calculate(new PriceContext(200, 0, LoyaltyCardType.Standard, 30, 1000));

        Assert.Equal(100, limitedByTotal.BonusUsed);
        Assert.Equal(100, limitedByTotal.Total);
        Assert.Equal(30, limitedByBalance.BonusUsed);
    }

    [Fact]
    public void Bonus_IsAppliedAfterOtherDiscounts()
    {
        var price = _calculator.Calculate(new PriceContext(400, 55, LoyaltyCardType.Premium, 500, 500));

        Assert.Equal(190, price.BonusUsed);
        Assert.Equal(190, price.Total);
        Assert.Equal("BONUS_REDEMPTION", price.Adjustments[^1].Code);
    }

    [Fact]
    public void Bonus_IsRoundedDownToWholePoints()
    {
        var price = _calculator.Calculate(new PriceContext(99, 0, LoyaltyCardType.Standard, 12.7m, 100));

        Assert.Equal(12, price.BonusUsed);
    }

    [Fact]
    public void Decorators_CanBeComposedInAnyOrder()
    {
        IPriceCalculator onlyPremium = new PremiumFreeDeliveryDecorator(new BasePriceCalculator());

        var price = onlyPremium.Calculate(new PriceContext(400, 55, LoyaltyCardType.Premium, 0, 0));

        Assert.Equal(400, price.Total);
        Assert.Equal(0, price.Discount);
    }
}
