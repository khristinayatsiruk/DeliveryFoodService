using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Domain.Orders.Events;
using FoodDelivery.Domain.Orders.States;

namespace FoodDelivery.Domain.Entities;

public class Order : Entity, IPrototype<Order>
{
    private readonly List<OrderStatusChanged> _pendingEvents = new();

    public Guid CustomerId { get; set; }
    public Guid RestaurantId { get; set; }
    public Guid? CourierId { get; private set; }
    public OrderStatus Status { get; private set; } = OrderStatus.Created;
    public DeliveryType DeliveryType { get; set; }
    public PaymentType PaymentType { get; set; }
    public string? DeliveryAddress { get; set; }
    public double? DeliveryLatitude { get; set; }
    public double? DeliveryLongitude { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Discount { get; set; }
    public decimal BonusUsed { get; set; }
    public decimal Total { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EstimatedDeliveryAt { get; set; }

    public User? Customer { get; set; }
    public Restaurant? Restaurant { get; set; }
    public Courier? Courier { get; set; }
    public Payment? Payment { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public List<OrderStatusHistory> StatusHistory { get; set; } = new();
    public List<DeliveryTrackingPoint> TrackingPoints { get; set; } = new();

    public IOrderState State => OrderStateFactory.For(Status);

    public IReadOnlyCollection<OrderStatusChanged> PendingEvents => _pendingEvents;

    public IReadOnlyList<OrderStatusChanged> DequeueEvents()
    {
        var events = _pendingEvents.ToList();
        _pendingEvents.Clear();
        return events;
    }

    public GeoPoint? DeliveryLocation =>
        DeliveryLatitude is { } lat && DeliveryLongitude is { } lng ? new GeoPoint(lat, lng) : null;

    public decimal CalculateSubtotal() => Items.Sum(i => i.Total);

    public void RecalculateTotal()
    {
        Subtotal = CalculateSubtotal();
        Total = Math.Max(0, Subtotal + DeliveryFee - Discount - BonusUsed);
    }

    public Order Clone()
    {
        var copy = new Order
        {
            CustomerId = CustomerId,
            RestaurantId = RestaurantId,
            DeliveryType = DeliveryType,
            PaymentType = PaymentType,
            DeliveryAddress = DeliveryAddress,
            DeliveryLatitude = DeliveryLatitude,
            DeliveryLongitude = DeliveryLongitude,
            Comment = Comment,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var item in Items)
        {
            var itemCopy = item.Clone();
            itemCopy.OrderId = copy.Id;
            copy.Items.Add(itemCopy);
        }

        copy.RecalculateTotal();
        return copy;
    }

    public void RefreshItemPrices(IReadOnlyDictionary<Guid, Dish> currentDishes)
    {
        if (StatusHistory.Count > 0)
        {
            throw new DomainException("Prices of a placed order cannot be changed.");
        }

        foreach (var item in Items)
        {
            if (currentDishes.TryGetValue(item.DishId, out var dish))
            {
                item.DishName = dish.Name;
                item.UnitPrice = dish.Price;
            }
        }

        RecalculateTotal();
    }

    public void ApplyPricing(decimal deliveryFee, decimal discount, decimal bonusUsed, DateTime estimatedDeliveryAt)
    {
        DeliveryFee = deliveryFee;
        Discount = discount;
        BonusUsed = bonusUsed;
        EstimatedDeliveryAt = estimatedDeliveryAt;
        RecalculateTotal();
    }

    public void Place()
    {
        if (StatusHistory.Count > 0)
        {
            throw new DomainException("Order has already been placed.");
        }

        if (Items.Count == 0)
        {
            throw new DomainException("Order must contain at least one item.");
        }

        RecalculateTotal();
        StatusHistory.Add(new OrderStatusHistory { OrderId = Id, Status = Status, ChangedAt = CreatedAt });
        Raise(null, Status);
    }

    public void Accept() => State.Accept(this);
    public void StartPreparing() => State.StartPreparing(this);
    public void StartDelivery(Guid courierId) => State.StartDelivery(this, courierId);
    public void MarkDelivered() => State.MarkDelivered(this);
    public void Cancel() => State.Cancel(this);

    internal void AssignCourier(Guid courierId) => CourierId = courierId;

    internal void TransitionTo(OrderStatus status)
    {
        var previous = Status;
        Status = status;

        if (status == OrderStatus.Delivered && Payment is { Method: PaymentType.Cash, Status: PaymentStatus.Pending } cashPayment)
        {
            cashPayment.MarkPaid(null, DateTime.UtcNow);
        }

        StatusHistory.Add(new OrderStatusHistory { OrderId = Id, Status = status, ChangedAt = DateTime.UtcNow });
        Raise(previous, status);
    }

    private void Raise(OrderStatus? previous, OrderStatus current) =>
        _pendingEvents.Add(new OrderStatusChanged(Id, CustomerId, RestaurantId, CourierId, previous, current, Total, DateTime.UtcNow));
}
