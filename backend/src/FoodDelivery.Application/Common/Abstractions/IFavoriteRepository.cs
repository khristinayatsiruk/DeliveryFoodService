using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Common.Abstractions;

public interface IFavoriteRepository
{
    Task<FavoriteRestaurant?> GetAsync(Guid userId, Guid restaurantId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetRestaurantIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    void Add(FavoriteRestaurant favorite);
    void Remove(FavoriteRestaurant favorite);
}
