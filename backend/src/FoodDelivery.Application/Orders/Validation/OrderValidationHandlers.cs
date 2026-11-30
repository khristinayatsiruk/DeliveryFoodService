using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Orders.Validation;

public sealed class RestaurantOpenHandler : OrderValidationHandler
{
    protected override OrderValidationResult Check(OrderValidationContext context)
    {
        if (!context.Restaurant.IsActive)
        {
            return OrderValidationResult.Fail("Restaurant is not accepting orders.");
        }

        return context.Restaurant.IsOpenAt(context.LocalTime)
            ? OrderValidationResult.Success
            : OrderValidationResult.Fail(
                $"Restaurant is closed now. Working hours: {context.Restaurant.OpensAt:HH\\:mm}–{context.Restaurant.ClosesAt:HH\\:mm}.");
    }
}

public sealed class DishAvailabilityHandler : OrderValidationHandler
{
    protected override OrderValidationResult Check(OrderValidationContext context)
    {
        var dishes = context.Dishes.ToDictionary(d => d.Id);
        var unavailable = context.Order.Items
            .Where(i => !dishes.TryGetValue(i.DishId, out var dish) || !dish.IsAvailable)
            .Select(i => i.DishName)
            .ToList();

        return unavailable.Count == 0
            ? OrderValidationResult.Success
            : OrderValidationResult.Fail($"Some dishes are no longer available: {string.Join(", ", unavailable)}.");
    }
}

public sealed class MinOrderAmountHandler : OrderValidationHandler
{
    protected override OrderValidationResult Check(OrderValidationContext context)
    {
        var subtotal = context.Order.CalculateSubtotal();
        return subtotal >= context.Restaurant.MinOrderAmount
            ? OrderValidationResult.Success
            : OrderValidationResult.Fail(
                $"Minimum order amount is {context.Restaurant.MinOrderAmount:0.##} UAH, current subtotal is {subtotal:0.##} UAH.");
    }
}

public sealed class DeliveryAddressHandler : OrderValidationHandler
{
    protected override OrderValidationResult Check(OrderValidationContext context)
    {
        if (context.Order.DeliveryType == DeliveryType.Pickup)
        {
            return OrderValidationResult.Success;
        }

        if (context.Order.DeliveryLocation is not { } destination || string.IsNullOrWhiteSpace(context.Order.DeliveryAddress))
        {
            return OrderValidationResult.Fail("Delivery address is required.");
        }

        var distance = context.Restaurant.Location.DistanceKmTo(destination);
        return distance <= context.MaxDeliveryDistanceKm
            ? OrderValidationResult.Success
            : OrderValidationResult.Fail(
                $"Address is outside the delivery zone ({distance:0.#} km, maximum {context.MaxDeliveryDistanceKm:0.#} km).");
    }
}
