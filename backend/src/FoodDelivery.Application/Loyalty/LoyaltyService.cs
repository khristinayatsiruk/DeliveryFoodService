using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Common.Models;
using FoodDelivery.Application.Notifications;
using FoodDelivery.Application.Pricing;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using Microsoft.Extensions.Options;

namespace FoodDelivery.Application.Loyalty;

public interface ILoyaltyService
{
    Task<LoyaltySummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<BonusTransactionDto>> GetTransactionsAsync(PageRequest page, CancellationToken cancellationToken = default);
    Task AccrueForDeliveredOrderAsync(Guid userId, Guid orderId, decimal orderTotal, CancellationToken cancellationToken = default);
}

public sealed class LoyaltyService : ILoyaltyService
{
    private readonly IUserRepository _users;
    private readonly IBonusTransactionRepository _transactions;
    private readonly ILoyaltyQueries _queries;
    private readonly INotificationSender _notifications;
    private readonly ICurrentUser _currentUser;
    private readonly LoyaltyOptions _options;

    public LoyaltyService(
        IUserRepository users,
        IBonusTransactionRepository transactions,
        ILoyaltyQueries queries,
        INotificationSender notifications,
        ICurrentUser currentUser,
        IOptions<LoyaltyOptions> options)
    {
        _users = users;
        _transactions = transactions;
        _queries = queries;
        _notifications = notifications;
        _currentUser = currentUser;
        _options = options.Value;
    }

    public async Task<LoyaltySummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var user = await LoadCurrentUserAsync(cancellationToken);
        var stats = await _queries.GetDeliveredStatsAsync(user.Id, cancellationToken);
        var recent = await _queries.GetTransactionsAsync(user.Id, new PageRequest(1, 10), cancellationToken);

        var (nextCard, ordersToNext, spentToNext) = user.LoyaltyCard switch
        {
            LoyaltyCardType.Standard => (LoyaltyCardType.Regular.ToString(),
                (int?)Math.Max(0, _options.RegularAfterOrders - stats.Count), (decimal?)null),
            LoyaltyCardType.Regular => (LoyaltyCardType.Premium.ToString(),
                (int?)Math.Max(0, _options.PremiumAfterOrders - stats.Count),
                (decimal?)Math.Max(0, _options.PremiumAfterSpent - stats.TotalSpent)),
            _ => ((string?)null, (int?)null, (decimal?)null)
        };

        return new LoyaltySummaryDto(
            user.LoyaltyCard.ToString(),
            user.BonusBalance,
            _options.AccrualRateFor(user.LoyaltyCard),
            user.LoyaltyCard == LoyaltyCardType.Premium,
            user.LoyaltyCard == LoyaltyCardType.Standard ? 0 : RegularCustomerDiscountDecorator.DiscountRate,
            stats.Count,
            stats.TotalSpent,
            nextCard,
            ordersToNext,
            spentToNext,
            recent.Items);
    }

    public async Task<PagedResult<BonusTransactionDto>> GetTransactionsAsync(PageRequest page, CancellationToken cancellationToken = default)
    {
        var user = await LoadCurrentUserAsync(cancellationToken);
        return await _queries.GetTransactionsAsync(user.Id, page, cancellationToken);
    }

    public async Task AccrueForDeliveredOrderAsync(Guid userId, Guid orderId, decimal orderTotal, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return;
        }

        var points = Math.Floor(orderTotal * _options.AccrualRateFor(user.LoyaltyCard));
        if (points > 0)
        {
            user.BonusBalance += points;
            _transactions.Add(new BonusTransaction
            {
                UserId = user.Id,
                OrderId = orderId,
                Amount = points,
                Type = BonusTransactionType.Accrual
            });

            await _notifications.SendAsync(user.Id, NotificationType.Bonus,
                $"Нараховано {points:0} бонусних балів. Баланс: {user.BonusBalance:0}.", orderId, cancellationToken);
        }

        var stats = await _queries.GetDeliveredStatsAsync(user.Id, cancellationToken);
        var eligibleCard = _options.CardFor(stats.Count, stats.TotalSpent);
        if (eligibleCard > user.LoyaltyCard)
        {
            user.LoyaltyCard = eligibleCard;
            await _notifications.SendAsync(user.Id, NotificationType.Bonus, CardUpgradeMessage(eligibleCard), null, cancellationToken);
        }
    }

    private static string CardUpgradeMessage(LoyaltyCardType card) => card switch
    {
        LoyaltyCardType.Premium => "Вітаємо! Ви отримали преміум-картку: безкоштовна доставка, знижка 5% та більше бонусів.",
        LoyaltyCardType.Regular => "Вітаємо! Ви стали постійним клієнтом: знижка 5% на всі замовлення.",
        _ => "Вашу картку лояльності оновлено."
    };

    private async Task<User> LoadCurrentUserAsync(CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException("Authentication is required.");
        }

        return await _users.GetByIdAsync(_currentUser.Id, cancellationToken)
            ?? throw new NotFoundException("User not found.");
    }
}
