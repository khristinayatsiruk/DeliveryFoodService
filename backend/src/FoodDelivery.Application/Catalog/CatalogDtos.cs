using System.ComponentModel.DataAnnotations;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Catalog;

public enum RestaurantSort
{
    Rating,
    DeliveryTime,
    PriceAsc,
    PriceDesc,
    Name
}

public sealed record RestaurantFilter
{
    public string? Search { get; init; }
    public Cuisine[]? Cuisines { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public int? MaxDeliveryMinutes { get; init; }
    public decimal? MinRating { get; init; }
    public bool OpenNow { get; init; }
    public bool IncludeInactive { get; init; }
    public IReadOnlyCollection<Guid>? RestaurantIds { get; init; }
    public RestaurantSort Sort { get; init; } = RestaurantSort.Rating;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record RestaurantSummaryDto(
    Guid Id,
    string Name,
    string? Description,
    string Cuisine,
    string Address,
    decimal Rating,
    int ReviewsCount,
    int AvgDeliveryMinutes,
    decimal MinOrderAmount,
    decimal? AvgDishPrice,
    TimeOnly OpensAt,
    TimeOnly ClosesAt,
    bool IsOpenNow,
    bool IsActive,
    string? ImageUrl);

public sealed record DishDto(
    Guid Id,
    Guid CategoryId,
    string Name,
    string? Description,
    decimal Price,
    int? WeightGrams,
    string? ImageUrl,
    bool IsAvailable);

public sealed record MenuCategoryDto(Guid Id, string Name, int SortOrder, IReadOnlyList<DishDto> Dishes);

public sealed record RestaurantDetailsDto(
    Guid Id,
    string Name,
    string? Description,
    string Cuisine,
    string Address,
    double Latitude,
    double Longitude,
    decimal Rating,
    int ReviewsCount,
    int AvgDeliveryMinutes,
    decimal MinOrderAmount,
    TimeOnly OpensAt,
    TimeOnly ClosesAt,
    bool IsOpenNow,
    bool IsActive,
    string? ImageUrl,
    IReadOnlyList<MenuCategoryDto> Menu);

public sealed record ReviewDto(Guid Id, string AuthorName, int Rating, string? Text, DateTime CreatedAt);

public sealed record CreateReviewRequest(
    Guid OrderId,
    [Range(1, 5)] int Rating,
    [StringLength(2000)] string? Text);

public sealed record RestaurantRequest(
    [Required, StringLength(200, MinimumLength = 2)] string Name,
    [StringLength(2000)] string? Description,
    Cuisine Cuisine,
    [Required, StringLength(256)] string Address,
    [Range(-90, 90)] double Latitude,
    [Range(-180, 180)] double Longitude,
    [Range(5, 240)] int AvgDeliveryMinutes,
    [Range(0, 100000)] decimal MinOrderAmount,
    TimeOnly OpensAt,
    TimeOnly ClosesAt,
    bool IsActive,
    [Url, StringLength(512)] string? ImageUrl);

public sealed record MenuCategoryRequest(
    [Required, StringLength(100, MinimumLength = 1)] string Name,
    int SortOrder);

public sealed record DishRequest(
    Guid CategoryId,
    [Required, StringLength(200, MinimumLength = 2)] string Name,
    [StringLength(2000)] string? Description,
    [Range(0.01, 100000)] decimal Price,
    [Range(1, 10000)] int? WeightGrams,
    [Url, StringLength(512)] string? ImageUrl,
    bool IsAvailable);

public sealed record DishAvailabilityRequest(bool IsAvailable);
