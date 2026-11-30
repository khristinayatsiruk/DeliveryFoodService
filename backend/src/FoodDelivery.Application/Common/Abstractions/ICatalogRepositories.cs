using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Common.Abstractions;

public interface IRestaurantRepository
{
    Task<Restaurant?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Restaurant?> GetWithCategoriesAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Restaurant?> GetWithReviewsAsync(Guid id, CancellationToken cancellationToken = default);
    void Add(Restaurant restaurant);
}

public interface IDishRepository
{
    Task<Dish?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Dish?> GetWithRestaurantAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Dish>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<bool> IsUsedInOrdersAsync(Guid dishId, CancellationToken cancellationToken = default);
    Task<bool> CategoryHasDishesAsync(Guid categoryId, CancellationToken cancellationToken = default);
    void Add(Dish dish);
    void Remove(Dish dish);
}

public interface IOrderReadRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
