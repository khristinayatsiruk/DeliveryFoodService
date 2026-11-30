using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Domain.Orders.States;

public abstract class OrderStateBase : IOrderState
{
    public abstract OrderStatus Status { get; }
    public virtual bool IsFinal => false;
    public virtual bool CanBeCancelled => false;

    public virtual void Accept(Order order) => throw Invalid("accepted");
    public virtual void StartPreparing(Order order) => throw Invalid("moved to preparing");
    public virtual void StartDelivery(Order order, Guid courierId) => throw Invalid("handed over to a courier");
    public virtual void MarkDelivered(Order order) => throw Invalid("marked as delivered");

    public virtual void Cancel(Order order)
    {
        if (!CanBeCancelled)
        {
            throw Invalid("cancelled");
        }

        order.TransitionTo(OrderStatus.Cancelled);
    }

    private DomainException Invalid(string action) =>
        new($"Order in status '{Status}' cannot be {action}.");
}
