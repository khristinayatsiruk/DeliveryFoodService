using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Pricing;

public abstract class PriceCalculatorDecorator : IPriceCalculator
{
    private readonly IPriceCalculator _inner;

    protected PriceCalculatorDecorator(IPriceCalculator inner)
    {
        _inner = inner;
    }

    public PriceBreakdown Calculate(PriceContext context) => Adjust(_inner.Calculate(context), context);

    protected abstract PriceBreakdown Adjust(PriceBreakdown price, PriceContext context);
}

public sealed class RegularCustomerDiscountDecorator : PriceCalculatorDecorator
{
    public const decimal DiscountRate = 0.05m;

    public RegularCustomerDiscountDecorator(IPriceCalculator inner) : base(inner) { }

    protected override PriceBreakdown Adjust(PriceBreakdown price, PriceContext context)
    {
        if (context.LoyaltyCard == LoyaltyCardType.Standard)
        {
            return price;
        }

        var discount = Math.Round(price.Subtotal * DiscountRate, 2);
        return (price with { Discount = price.Discount + discount })
            .With(new PriceAdjustment("REGULAR_DISCOUNT", "Знижка постійного клієнта 5%", -discount));
    }
}

public sealed class PremiumFreeDeliveryDecorator : PriceCalculatorDecorator
{
    public PremiumFreeDeliveryDecorator(IPriceCalculator inner) : base(inner) { }

    protected override PriceBreakdown Adjust(PriceBreakdown price, PriceContext context)
    {
        if (context.LoyaltyCard != LoyaltyCardType.Premium || price.DeliveryFee == 0)
        {
            return price;
        }

        var waived = price.DeliveryFee;
        return (price with { DeliveryFee = 0 })
            .With(new PriceAdjustment("PREMIUM_FREE_DELIVERY", "Безкоштовна доставка з преміум-карткою", -waived));
    }
}

public sealed class BonusRedemptionDecorator : PriceCalculatorDecorator
{
    public const decimal MaxShareOfTotal = 0.5m;

    public BonusRedemptionDecorator(IPriceCalculator inner) : base(inner) { }

    protected override PriceBreakdown Adjust(PriceBreakdown price, PriceContext context)
    {
        if (context.RequestedBonus <= 0 || context.BonusBalance <= 0)
        {
            return price;
        }

        var limit = Math.Floor(price.Total * MaxShareOfTotal);
        var bonus = Math.Floor(Math.Min(Math.Min(context.RequestedBonus, context.BonusBalance), limit));
        if (bonus <= 0)
        {
            return price;
        }

        return (price with { BonusUsed = price.BonusUsed + bonus })
            .With(new PriceAdjustment("BONUS_REDEMPTION", "Оплата бонусними балами", -bonus));
    }
}
