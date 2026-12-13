using FoodDelivery.Application.Events;
using FoodDelivery.Application.Statistics;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Domain.Orders.Events;
using FoodDelivery.Tests.Support;

namespace FoodDelivery.Tests.Patterns;

public class ObserverTests
{
    private static OrderStatusChanged Change(OrderStatus? from, OrderStatus to, decimal total = 300) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, from, to, total, DateTime.UtcNow);

    [Fact]
    public async Task Publisher_NotifiesAllSubscribersInOrder()
    {
        var log = new List<string>();
        var publisher = new OrderEventPublisher(new[] { new RecordingObserver("a", log), new RecordingObserver("b", log) });

        await publisher.PublishAsync(Change(null, OrderStatus.Created));

        Assert.Equal(new[] { "a:Created", "b:Created" }, log);
    }

    [Fact]
    public async Task Publisher_SupportsSubscribeAndUnsubscribe()
    {
        var log = new List<string>();
        var first = new RecordingObserver("a", log);
        var late = new RecordingObserver("late", log);
        var publisher = new OrderEventPublisher(new[] { first });

        publisher.Subscribe(late);
        publisher.Subscribe(late);
        await publisher.PublishAsync(Change(OrderStatus.Created, OrderStatus.Accepted));
        publisher.Unsubscribe(first);
        await publisher.PublishAsync(Change(OrderStatus.Accepted, OrderStatus.Preparing));

        Assert.Equal(new[] { "a:Accepted", "late:Accepted", "late:Preparing" }, log);
    }

    [Fact]
    public async Task StatisticsObserver_TracksActiveOrdersAndRevenue()
    {
        var metrics = new LiveOrderMetrics();
        var observer = new StatisticsObserver(metrics);

        await observer.OnStatusChangedAsync(Change(null, OrderStatus.Created, 300));
        await observer.OnStatusChangedAsync(Change(null, OrderStatus.Created, 200));
        await observer.OnStatusChangedAsync(Change(OrderStatus.Delivering, OrderStatus.Delivered, 300));
        await observer.OnStatusChangedAsync(Change(OrderStatus.Created, OrderStatus.Cancelled, 200));

        var snapshot = metrics.Snapshot();
        Assert.Equal(0, snapshot.ActiveOrders);
        Assert.Equal(300, snapshot.DeliveredRevenue);
        Assert.Equal(2, snapshot.TransitionsByStatus["Created"]);
    }
}
