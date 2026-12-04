using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Loyalty;

public sealed class LoyaltyOptions
{
    public const string SectionName = "Loyalty";

    public decimal StandardAccrualRate { get; init; } = 0.03m;
    public decimal RegularAccrualRate { get; init; } = 0.05m;
    public decimal PremiumAccrualRate { get; init; } = 0.07m;
    public int RegularAfterOrders { get; init; } = 5;
    public int PremiumAfterOrders { get; init; } = 15;
    public decimal PremiumAfterSpent { get; init; } = 10000m;

    public decimal AccrualRateFor(LoyaltyCardType card) => card switch
    {
        LoyaltyCardType.Premium => PremiumAccrualRate,
        LoyaltyCardType.Regular => RegularAccrualRate,
        _ => StandardAccrualRate
    };

    public LoyaltyCardType CardFor(int deliveredOrders, decimal totalSpent)
    {
        if (deliveredOrders >= PremiumAfterOrders || totalSpent >= PremiumAfterSpent)
        {
            return LoyaltyCardType.Premium;
        }

        return deliveredOrders >= RegularAfterOrders ? LoyaltyCardType.Regular : LoyaltyCardType.Standard;
    }
}
