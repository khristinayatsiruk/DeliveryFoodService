using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Common.Models;
using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Catalog;

public sealed class AdminCatalogService : IAdminCatalogService
{
    private readonly ICatalogQueries _queries;
    private readonly IRestaurantRepository _restaurants;
    private readonly IDishRepository _dishes;
    private readonly IUnitOfWork _unitOfWork;

    public AdminCatalogService(
        ICatalogQueries queries,
        IRestaurantRepository restaurants,
        IDishRepository dishes,
        IUnitOfWork unitOfWork)
    {
        _queries = queries;
        _restaurants = restaurants;
        _dishes = dishes;
        _unitOfWork = unitOfWork;
    }

    public Task<PagedResult<RestaurantSummaryDto>> SearchAsync(RestaurantFilter filter, CancellationToken cancellationToken = default) =>
        _queries.SearchRestaurantsAsync(filter with { IncludeInactive = true }, cancellationToken);

    public async Task<RestaurantDetailsDto> GetDetailsAsync(Guid restaurantId, CancellationToken cancellationToken = default) =>
        await _queries.GetRestaurantDetailsAsync(restaurantId, includeInactive: true, cancellationToken)
        ?? throw new NotFoundException("Restaurant not found.");

    public async Task<RestaurantDetailsDto> CreateRestaurantAsync(RestaurantRequest request, CancellationToken cancellationToken = default)
    {
        var restaurant = new Restaurant();
        Apply(restaurant, request);
        _restaurants.Add(restaurant);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetDetailsAsync(restaurant.Id, cancellationToken);
    }

    public async Task<RestaurantDetailsDto> UpdateRestaurantAsync(Guid restaurantId, RestaurantRequest request, CancellationToken cancellationToken = default)
    {
        var restaurant = await LoadRestaurantAsync(restaurantId, cancellationToken);
        Apply(restaurant, request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetDetailsAsync(restaurant.Id, cancellationToken);
    }

    public async Task DeactivateRestaurantAsync(Guid restaurantId, CancellationToken cancellationToken = default)
    {
        var restaurant = await LoadRestaurantAsync(restaurantId, cancellationToken);
        restaurant.IsActive = false;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<MenuCategoryDto> CreateCategoryAsync(Guid restaurantId, MenuCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var restaurant = await _restaurants.GetWithCategoriesAsync(restaurantId, cancellationToken)
            ?? throw new NotFoundException("Restaurant not found.");

        var category = restaurant.AddCategory(request.Name.Trim(), request.SortOrder);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new MenuCategoryDto(category.Id, category.Name, category.SortOrder, Array.Empty<DishDto>());
    }

    public async Task<MenuCategoryDto> UpdateCategoryAsync(Guid restaurantId, Guid categoryId, MenuCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var restaurant = await _restaurants.GetWithCategoriesAsync(restaurantId, cancellationToken)
            ?? throw new NotFoundException("Restaurant not found.");
        var category = restaurant.FindCategory(categoryId)
            ?? throw new NotFoundException("Category not found.");

        category.Name = request.Name.Trim();
        category.SortOrder = request.SortOrder;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new MenuCategoryDto(category.Id, category.Name, category.SortOrder, Array.Empty<DishDto>());
    }

    public async Task DeleteCategoryAsync(Guid restaurantId, Guid categoryId, CancellationToken cancellationToken = default)
    {
        var restaurant = await _restaurants.GetWithCategoriesAsync(restaurantId, cancellationToken)
            ?? throw new NotFoundException("Restaurant not found.");
        var category = restaurant.FindCategory(categoryId)
            ?? throw new NotFoundException("Category not found.");

        if (await _dishes.CategoryHasDishesAsync(categoryId, cancellationToken))
        {
            throw new ConflictException("Category contains dishes. Move or delete them first.");
        }

        restaurant.Categories.Remove(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<DishDto> CreateDishAsync(Guid restaurantId, DishRequest request, CancellationToken cancellationToken = default)
    {
        var restaurant = await _restaurants.GetWithCategoriesAsync(restaurantId, cancellationToken)
            ?? throw new NotFoundException("Restaurant not found.");
        EnsureCategoryBelongs(restaurant, request.CategoryId);

        var dish = new Dish { RestaurantId = restaurant.Id };
        Apply(dish, request);
        _dishes.Add(dish);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ToDto(dish);
    }

    public async Task<DishDto> UpdateDishAsync(Guid dishId, DishRequest request, CancellationToken cancellationToken = default)
    {
        var dish = await LoadDishAsync(dishId, cancellationToken);
        var restaurant = await _restaurants.GetWithCategoriesAsync(dish.RestaurantId, cancellationToken)
            ?? throw new NotFoundException("Restaurant not found.");
        EnsureCategoryBelongs(restaurant, request.CategoryId);

        Apply(dish, request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ToDto(dish);
    }

    public async Task<DishDto> SetDishAvailabilityAsync(Guid dishId, bool isAvailable, CancellationToken cancellationToken = default)
    {
        var dish = await LoadDishAsync(dishId, cancellationToken);
        dish.IsAvailable = isAvailable;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ToDto(dish);
    }

    public async Task DeleteDishAsync(Guid dishId, CancellationToken cancellationToken = default)
    {
        var dish = await LoadDishAsync(dishId, cancellationToken);

        if (await _dishes.IsUsedInOrdersAsync(dishId, cancellationToken))
        {
            throw new ConflictException("Dish is used in orders. Mark it as unavailable instead.");
        }

        _dishes.Remove(dish);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Restaurant> LoadRestaurantAsync(Guid id, CancellationToken cancellationToken) =>
        await _restaurants.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException("Restaurant not found.");

    private async Task<Dish> LoadDishAsync(Guid id, CancellationToken cancellationToken) =>
        await _dishes.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException("Dish not found.");

    private static void EnsureCategoryBelongs(Restaurant restaurant, Guid categoryId)
    {
        if (restaurant.FindCategory(categoryId) is null)
        {
            throw new BadRequestException("Category does not belong to this restaurant.");
        }
    }

    private static void Apply(Restaurant restaurant, RestaurantRequest request)
    {
        restaurant.Name = request.Name.Trim();
        restaurant.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        restaurant.Cuisine = request.Cuisine;
        restaurant.Address = request.Address.Trim();
        restaurant.Latitude = request.Latitude;
        restaurant.Longitude = request.Longitude;
        restaurant.AvgDeliveryMinutes = request.AvgDeliveryMinutes;
        restaurant.MinOrderAmount = request.MinOrderAmount;
        restaurant.OpensAt = request.OpensAt;
        restaurant.ClosesAt = request.ClosesAt;
        restaurant.IsActive = request.IsActive;
        restaurant.ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();
    }

    private static void Apply(Dish dish, DishRequest request)
    {
        dish.CategoryId = request.CategoryId;
        dish.Name = request.Name.Trim();
        dish.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        dish.Price = request.Price;
        dish.WeightGrams = request.WeightGrams;
        dish.ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();
        dish.IsAvailable = request.IsAvailable;
    }

    private static DishDto ToDto(Dish dish) => new(
        dish.Id, dish.CategoryId, dish.Name, dish.Description, dish.Price, dish.WeightGrams, dish.ImageUrl, dish.IsAvailable);
}
