using FoodDelivery.Application.Admin;
using FoodDelivery.Application.Common.Models;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Queries;

public sealed class AdminQueries : IAdminQueries
{
    private static readonly OrderStatus[] ActiveStatuses =
        { OrderStatus.Created, OrderStatus.Accepted, OrderStatus.Preparing, OrderStatus.Delivering };

    private readonly FoodDeliveryDbContext _context;

    public AdminQueries(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardCounters> GetCountersAsync(DateTime todayStartUtc, CancellationToken cancellationToken = default)
    {
        var today = _context.Orders.AsNoTracking().Where(o => o.CreatedAt >= todayStartUtc);
        var ordersToday = await today.CountAsync(cancellationToken);
        var deliveredToday = await today.CountAsync(o => o.Status == OrderStatus.Delivered, cancellationToken);
        var cancelledToday = await today.CountAsync(o => o.Status == OrderStatus.Cancelled, cancellationToken);
        var revenueToday = await today.Where(o => o.Status == OrderStatus.Delivered).SumAsync(o => (decimal?)o.Total, cancellationToken) ?? 0;

        var active = await _context.Orders.AsNoTracking()
            .Where(o => ActiveStatuses.Contains(o.Status))
            .GroupBy(o => o.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var customers = _context.Users.AsNoTracking().Where(u => u.Role == UserRole.Customer);
        var ratings = await _context.Restaurants.AsNoTracking()
            .Where(r => r.IsActive && r.Reviews.Any())
            .Select(r => (decimal?)r.Rating)
            .AverageAsync(cancellationToken);

        return new DashboardCounters(
            ordersToday,
            revenueToday,
            deliveredToday,
            cancelledToday,
            ActiveStatuses.ToDictionary(s => s.ToString(), s => active.FirstOrDefault(a => a.Key == s)?.Count ?? 0),
            await customers.CountAsync(cancellationToken),
            await customers.CountAsync(u => u.CreatedAt >= todayStartUtc, cancellationToken),
            await _context.Couriers.CountAsync(cancellationToken),
            await _context.Couriers.CountAsync(c => c.IsAvailable, cancellationToken),
            await _context.Restaurants.CountAsync(r => r.IsActive, cancellationToken),
            Math.Round(ratings ?? 0, 2));
    }

    public async Task<PagedResult<AdminUserDto>> SearchUsersAsync(AdminUserFilter filter, CancellationToken cancellationToken = default)
    {
        var page = new PageRequest(filter.Page, filter.PageSize);
        var users = _context.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{EscapeLike(filter.Search.Trim())}%";
            users = users.Where(u =>
                EF.Functions.ILike(u.Email, pattern, "\\") ||
                EF.Functions.ILike(u.FullName, pattern, "\\") ||
                (u.Phone != null && EF.Functions.ILike(u.Phone, pattern, "\\")));
        }

        if (filter.Role is { } role)
        {
            users = users.Where(u => u.Role == role);
        }

        if (filter.LoyaltyCard is { } card)
        {
            users = users.Where(u => u.LoyaltyCard == card);
        }

        var total = await users.CountAsync(cancellationToken);
        var items = await Project(users.OrderByDescending(u => u.CreatedAt).Skip(page.Skip).Take(page.SafePageSize))
            .ToListAsync(cancellationToken);

        return new PagedResult<AdminUserDto>(items, page.SafePage, page.SafePageSize, total);
    }

    public Task<AdminUserDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Project(_context.Users.AsNoTracking().Where(u => u.Id == userId)).FirstOrDefaultAsync(cancellationToken);

    private static IQueryable<AdminUserDto> Project(IQueryable<User> users) =>
        users.Select(u => new AdminUserDto(
            u.Id,
            u.Email,
            u.FullName,
            u.Phone,
            u.Role.ToString(),
            u.LoyaltyCard.ToString(),
            u.BonusBalance,
            u.CreatedAt,
            u.Orders.Count,
            u.Orders.Count(o => o.Status == OrderStatus.Delivered),
            u.Orders.Where(o => o.Status == OrderStatus.Delivered).Sum(o => (decimal?)o.Total) ?? 0,
            u.Orders.Max(o => (DateTime?)o.CreatedAt)));

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
