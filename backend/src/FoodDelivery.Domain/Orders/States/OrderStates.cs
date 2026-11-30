using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Domain.Orders.States;

public sealed class CreatedState : OrderStateBase
{
    public override OrderStatus Status => OrderStatus.Created;
    public override bool CanBeCancelled => true;
    public override void Accept(Order order) => order.TransitionTo(OrderStatus.Accepted);
}

public sealed class AcceptedState : OrderStateBase
{
    public override OrderStatus Status => OrderStatus.Accepted;
    public override bool CanBeCancelled => true;
    public override void StartPreparing(Order order) => order.TransitionTo(OrderStatus.Preparing);
}

public sealed class PreparingState : OrderStateBase
{
    public override OrderStatus Status => OrderStatus.Preparing;

    public override void StartDelivery(Order order, Guid courierId)
    {
        if (order.DeliveryType == DeliveryType.Pickup)
        {
            throw new DomainException("Pickup orders are not delivered by a courier.");
        }

        order.AssignCourier(courierId);
        order.TransitionTo(OrderStatus.Delivering);
    }

    public override void MarkDelivered(Order order)
    {
        if (order.DeliveryType != DeliveryType.Pickup)
        {
            throw new DomainException("Only pickup orders can be completed without delivery.");
        }

        order.TransitionTo(OrderStatus.Delivered);
    }
}

public sealed class DeliveringState : OrderStateBase
{
    public override OrderStatus Status => OrderStatus.Delivering;
    public override void MarkDelivered(Order order) => order.TransitionTo(OrderStatus.Delivered);
}

public sealed class DeliveredState : OrderStateBase
{
    public override OrderStatus Status => OrderStatus.Delivered;
    public override bool IsFinal => true;
}

public sealed class CancelledState : OrderStateBase
{
    public override OrderStatus Status => OrderStatus.Cancelled;
    public override bool IsFinal => true;
}
