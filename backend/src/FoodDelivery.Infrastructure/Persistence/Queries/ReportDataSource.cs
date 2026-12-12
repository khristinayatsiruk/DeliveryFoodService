using FoodDelivery.Application.Reports;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Queries;

public sealed class ReportDataSource : IReportDataSource
{
    private readonly FoodDeliveryDbContext _context;

    public ReportDataSource(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<OrderFact>> GetOrdersAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        var orders = await _context.Orders.AsNoTracking()
            .Where(o => o.CreatedAt >= fromUtc && o.CreatedAt < toUtc)
            .Select(o => new
            {
                o.Id,
                o.RestaurantId,
                RestaurantName = o.Restaurant!.Name,
                o.Status,
                o.DeliveryType,
                o.Subtotal,
                o.DeliveryFee,
                o.Discount,
                o.BonusUsed,
                o.Total,
                o.CreatedAt,
                Items = o.Items.Select(i => new { i.DishId, i.DishName, i.Quantity, Total = i.UnitPrice * i.Quantity }).ToList()
            })
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return orders.Select(o => new OrderFact(
                o.Id,
                o.RestaurantId,
                o.RestaurantName,
                o.Status.ToString(),
                o.DeliveryType.ToString(),
                o.Subtotal,
                o.DeliveryFee,
                o.Discount,
                o.BonusUsed,
                o.Total,
                DateTime.SpecifyKind(o.CreatedAt, DateTimeKind.Utc),
                o.Items.Select(i => new OrderItemFact(i.DishId, i.DishName, i.Quantity, i.Total)).ToList()))
            .ToList();
    }

    public async Task<IReadOnlyList<RestaurantFact>> GetRestaurantsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        var rows = await _context.Restaurants.AsNoTracking()
            .Select(r => new
            {
                r.Id,
                r.Name,
                r.Cuisine,
                r.IsActive,
                r.Rating,
                ReviewsCount = r.Reviews.Count,
                ReviewsInPeriod = r.Reviews.Count(v => v.CreatedAt >= fromUtc && v.CreatedAt < toUtc)
            })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new RestaurantFact(r.Id, r.Name, r.Cuisine.ToString(), r.IsActive, r.Rating, r.ReviewsCount, r.ReviewsInPeriod)).ToList();
    }
}
