using System.Collections.Concurrent;

namespace FoodDelivery.Application.Delivery.Tracking;

public interface IActiveDeliveryRegistry
{
    void Register(ActiveDelivery delivery);
    ActiveDelivery? Find(Guid orderId);
    ActiveDelivery? FindByCourier(Guid courierId);
    bool Remove(Guid orderId);
    bool Contains(Guid orderId);
    IReadOnlyList<ActiveDelivery> All();
}

public sealed class ActiveDeliveryRegistry : IActiveDeliveryRegistry
{
    private readonly ConcurrentDictionary<Guid, ActiveDelivery> _deliveries = new();

    public void Register(ActiveDelivery delivery) => _deliveries[delivery.OrderId] = delivery;

    public ActiveDelivery? Find(Guid orderId) => _deliveries.GetValueOrDefault(orderId);

    public ActiveDelivery? FindByCourier(Guid courierId) => _deliveries.Values.FirstOrDefault(d => d.CourierId == courierId);

    public bool Remove(Guid orderId) => _deliveries.TryRemove(orderId, out _);

    public bool Contains(Guid orderId) => _deliveries.ContainsKey(orderId);

    public IReadOnlyList<ActiveDelivery> All() => _deliveries.Values.ToList();
}
