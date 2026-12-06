using FoodDelivery.Application.Catalog;
using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Models;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Queries;

public sealed class CatalogQueries : ICatalogQueries
{
    private readonly FoodDeliveryDbContext _context;
    private readonly IRestaurantClock _clock;

    public CatalogQueries(FoodDeliveryDbContext context, IRestaurantClock clock)
    {
        _context = context;
        _clock = clock;
    }

    public async Task<PagedResult<RestaurantSummaryDto>> SearchRestaurantsAsync(RestaurantFilter filter, CancellationToken cancellationToken = default)
    {
        var now = _clock.LocalTimeNow();
        var page = new PageRequest(filter.Page, filter.PageSize);
        var restaurants = _context.Restaurants.AsNoTracking();

        if (!filter.IncludeInactive)
        {
            restaurants = restaurants.Where(r => r.IsActive);
        }

        if (filter.RestaurantIds is { } restaurantIds)
        {
            restaurants = restaurants.Where(r => restaurantIds.Contains(r.Id));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{EscapeLikePattern(filter.Search.Trim())}%";
            restaurants = restaurants.Where(r =>
                EF.Functions.ILike(r.Name, pattern) ||
                r.Dishes.Any(d => d.IsAvailable && EF.Functions.ILike(d.Name, pattern)));
        }

        if (filter.Cuisines is { Length: > 0 })
        {
            var cuisines = filter.Cuisines;
            restaurants = restaurants.Where(r => cuisines.Contains(r.Cuisine));
        }

        if (filter.MaxDeliveryMinutes is { } maxMinutes)
        {
            restaurants = restaurants.Where(r => r.AvgDeliveryMinutes <= maxMinutes);
        }

        if (filter.MinRating is { } minRating)
        {
            restaurants = restaurants.Where(r => r.Rating >= minRating);
        }

        if (filter.OpenNow)
        {
            restaurants = restaurants.Where(r => r.IsActive && (
                (r.OpensAt <= r.ClosesAt && r.OpensAt <= now && now < r.ClosesAt) ||
                (r.OpensAt > r.ClosesAt && (now >= r.OpensAt || now < r.ClosesAt))));
        }

        var rows = restaurants.Select(r => new RestaurantRow
        {
            Id = r.Id,
            Name = r.Name,
            Description = r.Description,
            Cuisine = r.Cuisine,
            Address = r.Address,
            Rating = r.Rating,
            ReviewsCount = r.Reviews.Count,
            AvgDeliveryMinutes = r.AvgDeliveryMinutes,
            MinOrderAmount = r.MinOrderAmount,
            AvgDishPrice = r.Dishes.Where(d => d.IsAvailable).Average(d => (decimal?)d.Price),
            OpensAt = r.OpensAt,
            ClosesAt = r.ClosesAt,
            IsActive = r.IsActive,
            ImageUrl = r.ImageUrl
        });

        if (filter.MinPrice is { } minPrice)
        {
            rows = rows.Where(r => r.AvgDishPrice >= minPrice);
        }

        if (filter.MaxPrice is { } maxPrice)
        {
            rows = rows.Where(r => r.AvgDishPrice <= maxPrice);
        }

        rows = filter.Sort switch
        {
            RestaurantSort.DeliveryTime => rows.OrderBy(r => r.AvgDeliveryMinutes).ThenByDescending(r => r.Rating),
            RestaurantSort.PriceAsc => rows.OrderBy(r => r.AvgDishPrice == null).ThenBy(r => r.AvgDishPrice),
            RestaurantSort.PriceDesc => rows.OrderBy(r => r.AvgDishPrice == null).ThenByDescending(r => r.AvgDishPrice),
            RestaurantSort.Name => rows.OrderBy(r => r.Name),
            _ => rows.OrderByDescending(r => r.Rating).ThenBy(r => r.Name)
        };

        var total = await rows.CountAsync(cancellationToken);
        var items = await rows.Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);

        var dtos = items.Select(r => new RestaurantSummaryDto(
            r.Id,
            r.Name,
            r.Description,
            r.Cuisine.ToString(),
            r.Address,
            r.Rating,
            r.ReviewsCount,
            r.AvgDeliveryMinutes,
            r.MinOrderAmount,
            r.AvgDishPrice is { } avg ? Math.Round(avg, 2) : null,
            r.OpensAt,
            r.ClosesAt,
            IsOpen(r.IsActive, r.OpensAt, r.ClosesAt, now),
            r.IsActive,
            r.ImageUrl)).ToList();

        return new PagedResult<RestaurantSummaryDto>(dtos, page.SafePage, page.SafePageSize, total);
    }

    public async Task<RestaurantDetailsDto?> GetRestaurantDetailsAsync(Guid id, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var restaurant = await _context.Restaurants
            .AsNoTracking()
            .Include(r => r.Categories)
            .Include(r => r.Dishes)
            .AsSplitQuery()
            .FirstOrDefaultAsync(r => r.Id == id && (includeInactive || r.IsActive), cancellationToken);

        if (restaurant is null)
        {
            return null;
        }

        var reviewsCount = await _context.Reviews.CountAsync(r => r.RestaurantId == id, cancellationToken);

        var menu = restaurant.Categories
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .Select(c => new MenuCategoryDto(
                c.Id,
                c.Name,
                c.SortOrder,
                restaurant.Dishes
                    .Where(d => d.CategoryId == c.Id)
                    .OrderBy(d => d.Name)
                    .Select(ToDishDto)
                    .ToList()))
            .ToList();

        return new RestaurantDetailsDto(
            restaurant.Id,
            restaurant.Name,
            restaurant.Description,
            restaurant.Cuisine.ToString(),
            restaurant.Address,
            restaurant.Latitude,
            restaurant.Longitude,
            restaurant.Rating,
            reviewsCount,
            restaurant.AvgDeliveryMinutes,
            restaurant.MinOrderAmount,
            restaurant.OpensAt,
            restaurant.ClosesAt,
            restaurant.IsOpenAt(_clock.LocalTimeNow()),
            restaurant.IsActive,
            restaurant.ImageUrl,
            menu);
    }

    public async Task<PagedResult<ReviewDto>> GetReviewsAsync(Guid restaurantId, PageRequest page, CancellationToken cancellationToken = default)
    {
        var reviews = _context.Reviews.AsNoTracking().Where(r => r.RestaurantId == restaurantId);
        var total = await reviews.CountAsync(cancellationToken);

        var items = await reviews
            .OrderByDescending(r => r.CreatedAt)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .Select(r => new ReviewDto(r.Id, r.User!.FullName, r.Rating, r.Text, r.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<ReviewDto>(items, page.SafePage, page.SafePageSize, total);
    }

    private static DishDto ToDishDto(Dish dish) => new(
        dish.Id, dish.CategoryId, dish.Name, dish.Description, dish.Price, dish.WeightGrams, dish.ImageUrl, dish.IsAvailable);

    private static bool IsOpen(bool isActive, TimeOnly opensAt, TimeOnly closesAt, TimeOnly now) =>
        new Restaurant { IsActive = isActive, OpensAt = opensAt, ClosesAt = closesAt }.IsOpenAt(now);

    private static string EscapeLikePattern(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private sealed class RestaurantRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public Cuisine Cuisine { get; init; }
        public string Address { get; init; } = string.Empty;
        public decimal Rating { get; init; }
        public int ReviewsCount { get; init; }
        public int AvgDeliveryMinutes { get; init; }
        public decimal MinOrderAmount { get; init; }
        public decimal? AvgDishPrice { get; init; }
        public TimeOnly OpensAt { get; init; }
        public TimeOnly ClosesAt { get; init; }
        public bool IsActive { get; init; }
        public string? ImageUrl { get; init; }
    }
}
