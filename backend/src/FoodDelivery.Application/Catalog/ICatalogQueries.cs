using FoodDelivery.Application.Common.Models;

namespace FoodDelivery.Application.Catalog;

public interface ICatalogQueries
{
    Task<PagedResult<RestaurantSummaryDto>> SearchRestaurantsAsync(RestaurantFilter filter, CancellationToken cancellationToken = default);
    Task<RestaurantDetailsDto?> GetRestaurantDetailsAsync(Guid id, bool includeInactive, CancellationToken cancellationToken = default);
    Task<PagedResult<ReviewDto>> GetReviewsAsync(Guid restaurantId, PageRequest page, CancellationToken cancellationToken = default);
}
