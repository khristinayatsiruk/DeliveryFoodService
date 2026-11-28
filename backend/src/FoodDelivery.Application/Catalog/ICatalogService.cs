using FoodDelivery.Application.Common.Models;

namespace FoodDelivery.Application.Catalog;

public interface ICatalogService
{
    Task<PagedResult<RestaurantSummaryDto>> SearchAsync(RestaurantFilter filter, CancellationToken cancellationToken = default);
    Task<RestaurantDetailsDto> GetDetailsAsync(Guid restaurantId, CancellationToken cancellationToken = default);
    Task<PagedResult<ReviewDto>> GetReviewsAsync(Guid restaurantId, PageRequest page, CancellationToken cancellationToken = default);
    Task<ReviewDto> AddReviewAsync(Guid restaurantId, CreateReviewRequest request, CancellationToken cancellationToken = default);
}
