using System.ComponentModel.DataAnnotations;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Admin;

public sealed record DashboardCounters(
    int OrdersToday,
    decimal RevenueToday,
    int DeliveredToday,
    int CancelledToday,
    IReadOnlyDictionary<string, int> ActiveByStatus,
    int CustomersTotal,
    int NewCustomersToday,
    int CouriersTotal,
    int CouriersAvailable,
    int RestaurantsActive,
    decimal AverageRating);

public sealed record DailyRevenuePoint(DateOnly Date, int Orders, decimal Revenue);

public sealed record AdminDashboardDto(
    DashboardCounters Counters,
    IReadOnlyList<DailyRevenuePoint> LastWeek,
    int LiveDeliveries);

public sealed record AdminUserFilter
{
    public string? Search { get; init; }
    public UserRole? Role { get; init; }
    public LoyaltyCardType? LoyaltyCard { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record AdminUserDto(
    Guid Id,
    string Email,
    string FullName,
    string? Phone,
    string Role,
    string LoyaltyCard,
    decimal BonusBalance,
    DateTime CreatedAt,
    int OrdersCount,
    int DeliveredOrders,
    decimal TotalSpent,
    DateTime? LastOrderAt);

public sealed record SetLoyaltyCardRequest(LoyaltyCardType Card);

public sealed record AdjustBonusRequest(
    [Range(-100000, 100000)] decimal Amount,
    [Required, StringLength(200, MinimumLength = 3)] string Reason);
