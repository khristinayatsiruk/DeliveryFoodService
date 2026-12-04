using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Repositories;

public sealed class NotificationRepository : INotificationRepository
{
    private readonly FoodDeliveryDbContext _context;

    public NotificationRepository(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public Task<Notification?> GetAsync(Guid id, Guid userId, CancellationToken cancellationToken = default) =>
        _context.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, cancellationToken);

    public Task<List<Notification>> GetUnreadAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _context.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync(cancellationToken);

    public void Add(Notification notification) => _context.Notifications.Add(notification);
}
