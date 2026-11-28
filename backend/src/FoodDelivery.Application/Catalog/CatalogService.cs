using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Common.Models;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Catalog;

public sealed class CatalogService : ICatalogService
{
    private readonly ICatalogQueries _queries;
    private readonly IRestaurantRepository _restaurants;
    private readonly IOrderReadRepository _orders;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public CatalogService(
        ICatalogQueries queries,
        IRestaurantRepository restaurants,
        IOrderReadRepository orders,
        IUserRepository users,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _queries = queries;
        _restaurants = restaurants;
        _orders = orders;
        _users = users;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public Task<PagedResult<RestaurantSummaryDto>> SearchAsync(RestaurantFilter filter, CancellationToken cancellationToken = default) =>
        _queries.SearchRestaurantsAsync(filter with { IncludeInactive = false }, cancellationToken);

    public async Task<RestaurantDetailsDto> GetDetailsAsync(Guid restaurantId, CancellationToken cancellationToken = default) =>
        await _queries.GetRestaurantDetailsAsync(restaurantId, includeInactive: false, cancellationToken)
        ?? throw new NotFoundException("Restaurant not found.");

    public async Task<PagedResult<ReviewDto>> GetReviewsAsync(Guid restaurantId, PageRequest page, CancellationToken cancellationToken = default)
    {
        _ = await _restaurants.GetByIdAsync(restaurantId, cancellationToken)
            ?? throw new NotFoundException("Restaurant not found.");
        return await _queries.GetReviewsAsync(restaurantId, page, cancellationToken);
    }

    public async Task<ReviewDto> AddReviewAsync(Guid restaurantId, CreateReviewRequest request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException("Authentication is required.");
        }

        var restaurant = await _restaurants.GetWithReviewsAsync(restaurantId, cancellationToken)
            ?? throw new NotFoundException("Restaurant not found.");

        var order = await _orders.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null || order.CustomerId != _currentUser.Id || order.RestaurantId != restaurantId)
        {
            throw new NotFoundException("Order not found.");
        }

        if (order.Status != OrderStatus.Delivered)
        {
            throw new BadRequestException("Only delivered orders can be reviewed.");
        }

        if (restaurant.HasReviewForOrder(order.Id))
        {
            throw new ConflictException("This order has already been reviewed.");
        }

        var author = await _users.GetByIdAsync(_currentUser.Id, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        var review = new Review
        {
            UserId = author.Id,
            RestaurantId = restaurant.Id,
            OrderId = order.Id,
            Rating = request.Rating,
            Text = string.IsNullOrWhiteSpace(request.Text) ? null : request.Text.Trim()
        };

        restaurant.AddReview(review);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ReviewDto(review.Id, author.FullName, review.Rating, review.Text, review.CreatedAt);
    }
}
