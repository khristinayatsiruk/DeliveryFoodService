using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Domain.Orders.States;

public interface IOrderState
{
    OrderStatus Status { get; }
    bool IsFinal { get; }
    bool CanBeCancelled { get; }
    void Accept(Order order);
    void StartPreparing(Order order);
    void StartDelivery(Order order, Guid courierId);
    void MarkDelivered(Order order);
    void Cancel(Order order);
}
