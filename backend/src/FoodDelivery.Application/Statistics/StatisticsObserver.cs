using FoodDelivery.Application.Events;
using FoodDelivery.Domain.Orders.Events;

namespace FoodDelivery.Application.Statistics;

public sealed class StatisticsObserver : IOrderObserver
{
    private readonly ILiveOrderMetrics _metrics;

    public StatisticsObserver(ILiveOrderMetrics metrics)
    {
        _metrics = metrics;
    }

    public Task OnStatusChangedAsync(OrderStatusChanged change, CancellationToken cancellationToken = default)
    {
        _metrics.Record(change.OldStatus, change.NewStatus, change.Total);
        return Task.CompletedTask;
    }
}
