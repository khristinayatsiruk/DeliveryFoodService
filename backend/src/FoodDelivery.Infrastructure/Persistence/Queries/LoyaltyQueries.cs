using FoodDelivery.Application.Common.Models;
using FoodDelivery.Application.Loyalty;
using FoodDelivery.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Queries;

public sealed class LoyaltyQueries : ILoyaltyQueries
{
    private readonly FoodDeliveryDbContext _context;

    public LoyaltyQueries(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public async Task<DeliveredStats> GetDeliveredStatsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var delivered = _context.Orders.Where(o => o.CustomerId == userId && o.Status == OrderStatus.Delivered);
        var count = await delivered.CountAsync(cancellationToken);
        var spent = await delivered.SumAsync(o => (decimal?)o.Total, cancellationToken) ?? 0m;
        return new DeliveredStats(count, spent);
    }

    public async Task<PagedResult<BonusTransactionDto>> GetTransactionsAsync(Guid userId, PageRequest page, CancellationToken cancellationToken = default)
    {
        var transactions = _context.BonusTransactions.AsNoTracking().Where(t => t.UserId == userId);
        var total = await transactions.CountAsync(cancellationToken);
        var rows = await transactions
            .OrderByDescending(t => t.CreatedAt)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);

        var items = rows.Select(t => new BonusTransactionDto(t.Id, t.Type.ToString(), t.Amount, t.OrderId, t.CreatedAt)).ToList();
        return new PagedResult<BonusTransactionDto>(items, page.SafePage, page.SafePageSize, total);
    }
}
