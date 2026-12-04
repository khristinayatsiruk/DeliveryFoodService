using System.Collections.Concurrent;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Statistics;

public sealed record LiveMetricsDto(
    DateTime Since,
    IReadOnlyDictionary<string, int> TransitionsByStatus,
    int ActiveOrders,
    decimal DeliveredRevenue);

public interface ILiveOrderMetrics
{
    void Record(OrderStatus? previous, OrderStatus current, decimal total);
    LiveMetricsDto Snapshot();
}

public sealed class LiveOrderMetrics : ILiveOrderMetrics
{
    private readonly ConcurrentDictionary<OrderStatus, int> _transitions = new();
    private readonly DateTime _since = DateTime.UtcNow;
    private readonly object _sync = new();
    private int _activeOrders;
    private decimal _deliveredRevenue;

    public void Record(OrderStatus? previous, OrderStatus current, decimal total)
    {
        _transitions.AddOrUpdate(current, 1, (_, count) => count + 1);

        lock (_sync)
        {
            if (previous is null)
            {
                _activeOrders++;
            }

            if (current is OrderStatus.Delivered or OrderStatus.Cancelled)
            {
                _activeOrders = Math.Max(0, _activeOrders - 1);
            }

            if (current == OrderStatus.Delivered)
            {
                _deliveredRevenue += total;
            }
        }
    }

    public LiveMetricsDto Snapshot()
    {
        lock (_sync)
        {
            return new LiveMetricsDto(
                _since,
                _transitions.ToDictionary(p => p.Key.ToString(), p => p.Value),
                _activeOrders,
                _deliveredRevenue);
        }
    }
}
