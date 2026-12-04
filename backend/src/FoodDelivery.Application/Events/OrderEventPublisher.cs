using FoodDelivery.Domain.Orders.Events;

namespace FoodDelivery.Application.Events;

public interface IOrderEventPublisher
{
    void Subscribe(IOrderObserver observer);
    void Unsubscribe(IOrderObserver observer);
    Task PublishAsync(OrderStatusChanged change, CancellationToken cancellationToken = default);
}

public sealed class OrderEventPublisher : IOrderEventPublisher
{
    private readonly List<IOrderObserver> _observers = new();

    public OrderEventPublisher(IEnumerable<IOrderObserver> observers)
    {
        foreach (var observer in observers)
        {
            Subscribe(observer);
        }
    }

    public void Subscribe(IOrderObserver observer)
    {
        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
        }
    }

    public void Unsubscribe(IOrderObserver observer) => _observers.Remove(observer);

    public async Task PublishAsync(OrderStatusChanged change, CancellationToken cancellationToken = default)
    {
        foreach (var observer in _observers.ToList())
        {
            await observer.OnStatusChangedAsync(change, cancellationToken);
        }
    }
}
