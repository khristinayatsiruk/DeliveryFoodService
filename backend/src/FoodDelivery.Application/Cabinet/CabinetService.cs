using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Favorites;
using FoodDelivery.Application.Loyalty;
using FoodDelivery.Application.Notifications;
using FoodDelivery.Application.Orders;
using FoodDelivery.Application.Users;

namespace FoodDelivery.Application.Cabinet;

public sealed record CabinetOverviewDto(
    UserDto Profile,
    LoyaltySummaryDto Loyalty,
    int TotalOrders,
    IReadOnlyList<OrderSummaryDto> ActiveOrders,
    IReadOnlyList<OrderSummaryDto> RecentOrders,
    int FavoritesCount,
    int UnreadNotifications);

public interface ICabinetService
{
    Task<CabinetOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);
}

public sealed class CabinetService : ICabinetService
{
    private readonly IProfileService _profile;
    private readonly ILoyaltyService _loyalty;
    private readonly IOrderQueries _orders;
    private readonly IFavoritesService _favorites;
    private readonly INotificationService _notifications;
    private readonly ICurrentUser _currentUser;

    public CabinetService(
        IProfileService profile,
        ILoyaltyService loyalty,
        IOrderQueries orders,
        IFavoritesService favorites,
        INotificationService notifications,
        ICurrentUser currentUser)
    {
        _profile = profile;
        _loyalty = loyalty;
        _orders = orders;
        _favorites = favorites;
        _notifications = notifications;
        _currentUser = currentUser;
    }

    public async Task<CabinetOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException("Authentication is required.");
        }

        var profile = await _profile.GetAsync(cancellationToken);
        var loyalty = await _loyalty.GetSummaryAsync(cancellationToken);
        var recent = await _orders.SearchAsync(new OrderFilter { CustomerId = _currentUser.Id, PageSize = 5 }, cancellationToken);
        var active = await _orders.GetActiveAsync(_currentUser.Id, cancellationToken);
        var favoriteIds = await _favorites.GetIdsAsync(cancellationToken);
        var unread = await _notifications.CountUnreadAsync(cancellationToken);

        return new CabinetOverviewDto(profile, loyalty, recent.TotalCount, active, recent.Items, favoriteIds.Count, unread);
    }
}
