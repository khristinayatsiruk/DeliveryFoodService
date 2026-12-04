using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Common.Models;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Notifications;

public interface INotificationService
{
    Task<PagedResult<NotificationDto>> GetAsync(bool unreadOnly, PageRequest page, CancellationToken cancellationToken = default);
    Task<int> CountUnreadAsync(CancellationToken cancellationToken = default);
    Task<NotificationDto> MarkReadAsync(Guid notificationId, CancellationToken cancellationToken = default);
    Task<int> MarkAllReadAsync(CancellationToken cancellationToken = default);
    Task<int> BroadcastPromotionAsync(string message, CancellationToken cancellationToken = default);
}

public sealed class NotificationService : INotificationService
{
    private readonly INotificationQueries _queries;
    private readonly INotificationRepository _notifications;
    private readonly INotificationSender _sender;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public NotificationService(
        INotificationQueries queries,
        INotificationRepository notifications,
        INotificationSender sender,
        IUserRepository users,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _queries = queries;
        _notifications = notifications;
        _sender = sender;
        _users = users;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public Task<PagedResult<NotificationDto>> GetAsync(bool unreadOnly, PageRequest page, CancellationToken cancellationToken = default) =>
        _queries.GetAsync(CurrentUserId(), unreadOnly, page, cancellationToken);

    public Task<int> CountUnreadAsync(CancellationToken cancellationToken = default) =>
        _queries.CountUnreadAsync(CurrentUserId(), cancellationToken);

    public async Task<NotificationDto> MarkReadAsync(Guid notificationId, CancellationToken cancellationToken = default)
    {
        var notification = await _notifications.GetAsync(notificationId, CurrentUserId(), cancellationToken)
            ?? throw new NotFoundException("Notification not found.");

        notification.IsRead = true;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return NotificationDto.From(notification);
    }

    public async Task<int> MarkAllReadAsync(CancellationToken cancellationToken = default)
    {
        var unread = await _notifications.GetUnreadAsync(CurrentUserId(), cancellationToken);
        unread.ForEach(n => n.IsRead = true);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return unread.Count;
    }

    public async Task<int> BroadcastPromotionAsync(string message, CancellationToken cancellationToken = default)
    {
        var customerIds = await _users.GetIdsByRoleAsync(UserRole.Customer, cancellationToken);
        foreach (var customerId in customerIds)
        {
            await _sender.SendAsync(customerId, NotificationType.Promotion, message.Trim(), null, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return customerIds.Count;
    }

    private Guid CurrentUserId() =>
        _currentUser.IsAuthenticated ? _currentUser.Id : throw new UnauthorizedException("Authentication is required.");
}
