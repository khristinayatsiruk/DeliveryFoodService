using FoodDelivery.Application.Common.Models;

namespace FoodDelivery.Application.Catalog;

public interface IAdminCatalogService
{
    Task<PagedResult<RestaurantSummaryDto>> SearchAsync(RestaurantFilter filter, CancellationToken cancellationToken = default);
    Task<RestaurantDetailsDto> GetDetailsAsync(Guid restaurantId, CancellationToken cancellationToken = default);
    Task<RestaurantDetailsDto> CreateRestaurantAsync(RestaurantRequest request, CancellationToken cancellationToken = default);
    Task<RestaurantDetailsDto> UpdateRestaurantAsync(Guid restaurantId, RestaurantRequest request, CancellationToken cancellationToken = default);
    Task DeactivateRestaurantAsync(Guid restaurantId, CancellationToken cancellationToken = default);
    Task<MenuCategoryDto> CreateCategoryAsync(Guid restaurantId, MenuCategoryRequest request, CancellationToken cancellationToken = default);
    Task<MenuCategoryDto> UpdateCategoryAsync(Guid restaurantId, Guid categoryId, MenuCategoryRequest request, CancellationToken cancellationToken = default);
    Task DeleteCategoryAsync(Guid restaurantId, Guid categoryId, CancellationToken cancellationToken = default);
    Task<DishDto> CreateDishAsync(Guid restaurantId, DishRequest request, CancellationToken cancellationToken = default);
    Task<DishDto> UpdateDishAsync(Guid dishId, DishRequest request, CancellationToken cancellationToken = default);
    Task<DishDto> SetDishAvailabilityAsync(Guid dishId, bool isAvailable, CancellationToken cancellationToken = default);
    Task DeleteDishAsync(Guid dishId, CancellationToken cancellationToken = default);
}
