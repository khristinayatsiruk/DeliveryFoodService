using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Domain.Orders.States;

public static class OrderStateFactory
{
    private static readonly IReadOnlyDictionary<OrderStatus, IOrderState> States = new Dictionary<OrderStatus, IOrderState>
    {
        [OrderStatus.Created] = new CreatedState(),
        [OrderStatus.Accepted] = new AcceptedState(),
        [OrderStatus.Preparing] = new PreparingState(),
        [OrderStatus.Delivering] = new DeliveringState(),
        [OrderStatus.Delivered] = new DeliveredState(),
        [OrderStatus.Cancelled] = new CancelledState()
    };

    public static IOrderState For(OrderStatus status) => States[status];
}
