using FoodDelivery.Application.Loyalty;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Tests.Patterns;

public class LoyaltyRulesTests
{
    private readonly LoyaltyOptions _options = new();

    [Theory]
    [InlineData(0, 0, LoyaltyCardType.Standard)]
    [InlineData(4, 3000, LoyaltyCardType.Standard)]
    [InlineData(5, 1000, LoyaltyCardType.Regular)]
    [InlineData(14, 9999, LoyaltyCardType.Regular)]
    [InlineData(15, 2000, LoyaltyCardType.Premium)]
    [InlineData(2, 10000, LoyaltyCardType.Premium)]
    public void CardFor_UpgradesByOrdersOrSpending(int orders, decimal spent, LoyaltyCardType expected)
    {
        Assert.Equal(expected, _options.CardFor(orders, spent));
    }

    [Theory]
    [InlineData(LoyaltyCardType.Standard, 0.03)]
    [InlineData(LoyaltyCardType.Regular, 0.05)]
    [InlineData(LoyaltyCardType.Premium, 0.07)]
    public void AccrualRate_GrowsWithCard(LoyaltyCardType card, double rate)
    {
        Assert.Equal((decimal)rate, _options.AccrualRateFor(card));
    }
}
