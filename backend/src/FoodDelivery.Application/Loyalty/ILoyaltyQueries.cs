using FoodDelivery.Application.Common.Models;

namespace FoodDelivery.Application.Loyalty;

public interface ILoyaltyQueries
{
    Task<DeliveredStats> GetDeliveredStatsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<PagedResult<BonusTransactionDto>> GetTransactionsAsync(Guid userId, PageRequest page, CancellationToken cancellationToken = default);
}
