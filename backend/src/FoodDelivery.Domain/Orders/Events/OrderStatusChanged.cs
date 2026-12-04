using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Domain.Orders.Events;

public sealed record OrderStatusChanged(
    Guid OrderId,
    Guid CustomerId,
    Guid RestaurantId,
    Guid? CourierId,
    OrderStatus? OldStatus,
    OrderStatus NewStatus,
    decimal Total,
    DateTime OccurredAt);
