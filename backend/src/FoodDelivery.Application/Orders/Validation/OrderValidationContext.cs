using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Orders.Validation;

public sealed record OrderValidationContext(
    Order Order,
    Restaurant Restaurant,
    IReadOnlyCollection<Dish> Dishes,
    TimeOnly LocalTime,
    double MaxDeliveryDistanceKm);

public sealed record OrderValidationResult(bool IsValid, string? Error)
{
    public static OrderValidationResult Success { get; } = new(true, null);
    public static OrderValidationResult Fail(string error) => new(false, error);
}
