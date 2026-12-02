using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Pricing;

public sealed record PriceContext(
    decimal Subtotal,
    decimal DeliveryFee,
    LoyaltyCardType LoyaltyCard,
    decimal BonusBalance,
    decimal RequestedBonus);

public sealed record PriceAdjustment(string Code, string Description, decimal Amount);

public sealed record PriceBreakdown(
    decimal Subtotal,
    decimal DeliveryFee,
    decimal Discount,
    decimal BonusUsed,
    IReadOnlyList<PriceAdjustment> Adjustments)
{
    public decimal Total => Math.Max(0, Subtotal + DeliveryFee - Discount - BonusUsed);

    public PriceBreakdown With(PriceAdjustment adjustment) =>
        this with { Adjustments = Adjustments.Append(adjustment).ToList() };
}
