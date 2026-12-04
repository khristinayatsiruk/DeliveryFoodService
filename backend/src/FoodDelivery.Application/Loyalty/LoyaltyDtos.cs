namespace FoodDelivery.Application.Loyalty;

public sealed record BonusTransactionDto(Guid Id, string Type, decimal Amount, Guid? OrderId, DateTime CreatedAt);

public sealed record LoyaltySummaryDto(
    string Card,
    decimal BonusBalance,
    decimal AccrualRate,
    bool FreeDelivery,
    decimal RegularDiscountRate,
    int DeliveredOrders,
    decimal TotalSpent,
    string? NextCard,
    int? OrdersToNextCard,
    decimal? SpentToNextCard,
    IReadOnlyList<BonusTransactionDto> RecentTransactions);

public sealed record DeliveredStats(int Count, decimal TotalSpent);
