using FoodDelivery.Domain.Orders.Events;

namespace FoodDelivery.Application.Events;

public interface IOrderObserver
{
    Task OnStatusChangedAsync(OrderStatusChanged change, CancellationToken cancellationToken = default);
}
