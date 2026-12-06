using System.ComponentModel.DataAnnotations;

namespace FoodDelivery.Application.Cart;

public sealed record CartItemDto(
    Guid Id,
    Guid DishId,
    string DishName,
    decimal UnitPrice,
    int Quantity,
    decimal Total,
    bool IsAvailable);

public sealed record CartDto(
    Guid? RestaurantId,
    string? RestaurantName,
    decimal MinOrderAmount,
    IReadOnlyList<CartItemDto> Items,
    decimal Subtotal,
    int TotalQuantity,
    bool MeetsMinOrderAmount)
{
    public static CartDto Empty { get; } = new(null, null, 0, Array.Empty<CartItemDto>(), 0, 0, false);
}

public sealed record AddCartItemRequest(
    Guid DishId,
    [Range(1, 50)] int Quantity,
    bool ReplaceCart);

public sealed record UpdateCartItemRequest([Range(1, 50)] int Quantity);

public sealed record RepeatToCartResult(CartDto Cart, IReadOnlyList<string> SkippedDishes);
