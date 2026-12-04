using FoodDelivery.Application.Events;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Domain.Orders.Events;

namespace FoodDelivery.Application.Loyalty;

public sealed class LoyaltyObserver : IOrderObserver
{
    private readonly ILoyaltyService _loyalty;

    public LoyaltyObserver(ILoyaltyService loyalty)
    {
        _loyalty = loyalty;
    }

    public Task OnStatusChangedAsync(OrderStatusChanged change, CancellationToken cancellationToken = default) =>
        change.NewStatus == OrderStatus.Delivered
            ? _loyalty.AccrueForDeliveredOrderAsync(change.CustomerId, change.OrderId, change.Total, cancellationToken)
            : Task.CompletedTask;
}
