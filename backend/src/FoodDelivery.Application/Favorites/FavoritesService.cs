using FoodDelivery.Application.Catalog;
using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Favorites;

public interface IFavoritesService
{
    Task<IReadOnlyList<RestaurantSummaryDto>> GetAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetIdsAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Guid restaurantId, CancellationToken cancellationToken = default);
    Task RemoveAsync(Guid restaurantId, CancellationToken cancellationToken = default);
}

public sealed class FavoritesService : IFavoritesService
{
    private readonly IFavoriteRepository _favorites;
    private readonly IRestaurantRepository _restaurants;
    private readonly ICatalogQueries _catalog;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public FavoritesService(
        IFavoriteRepository favorites,
        IRestaurantRepository restaurants,
        ICatalogQueries catalog,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _favorites = favorites;
        _restaurants = restaurants;
        _catalog = catalog;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<RestaurantSummaryDto>> GetAsync(CancellationToken cancellationToken = default)
    {
        var ids = await _favorites.GetRestaurantIdsAsync(CurrentUserId(), cancellationToken);
        if (ids.Count == 0)
        {
            return Array.Empty<RestaurantSummaryDto>();
        }

        var result = await _catalog.SearchRestaurantsAsync(new RestaurantFilter
        {
            RestaurantIds = ids,
            Sort = RestaurantSort.Name,
            PageSize = 100
        }, cancellationToken);

        return result.Items;
    }

    public Task<IReadOnlyList<Guid>> GetIdsAsync(CancellationToken cancellationToken = default) =>
        _favorites.GetRestaurantIdsAsync(CurrentUserId(), cancellationToken);

    public async Task AddAsync(Guid restaurantId, CancellationToken cancellationToken = default)
    {
        var userId = CurrentUserId();
        var restaurant = await _restaurants.GetByIdAsync(restaurantId, cancellationToken);
        if (restaurant is not { IsActive: true })
        {
            throw new NotFoundException("Restaurant not found.");
        }

        if (await _favorites.GetAsync(userId, restaurantId, cancellationToken) is not null)
        {
            return;
        }

        _favorites.Add(new FavoriteRestaurant { UserId = userId, RestaurantId = restaurantId });
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(Guid restaurantId, CancellationToken cancellationToken = default)
    {
        var favorite = await _favorites.GetAsync(CurrentUserId(), restaurantId, cancellationToken);
        if (favorite is null)
        {
            return;
        }

        _favorites.Remove(favorite);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private Guid CurrentUserId() =>
        _currentUser.IsAuthenticated ? _currentUser.Id : throw new UnauthorizedException("Authentication is required.");
}
