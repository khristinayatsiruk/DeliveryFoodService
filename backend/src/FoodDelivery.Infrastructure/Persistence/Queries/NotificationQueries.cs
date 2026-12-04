using FoodDelivery.Application.Common.Models;
using FoodDelivery.Application.Notifications;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Queries;

public sealed class NotificationQueries : INotificationQueries
{
    private readonly FoodDeliveryDbContext _context;

    public NotificationQueries(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<NotificationDto>> GetAsync(Guid userId, bool unreadOnly, PageRequest page, CancellationToken cancellationToken = default)
    {
        var notifications = _context.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        if (unreadOnly)
        {
            notifications = notifications.Where(n => !n.IsRead);
        }

        var total = await notifications.CountAsync(cancellationToken);
        var items = await notifications
            .OrderByDescending(n => n.CreatedAt)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<NotificationDto>(items.Select(NotificationDto.From).ToList(), page.SafePage, page.SafePageSize, total);
    }

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _context.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);
}
