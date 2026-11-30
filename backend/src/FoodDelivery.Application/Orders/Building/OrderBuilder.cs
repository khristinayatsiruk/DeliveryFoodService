using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Orders.Building;

public sealed class OrderBuilder
{
    private readonly List<(Dish Dish, int Quantity)> _items = new();
    private User? _customer;
    private Restaurant? _restaurant;
    private DeliveryType? _deliveryType;
    private PaymentType? _paymentType;
    private string? _deliveryAddress;
    private GeoPoint? _deliveryLocation;
    private string? _comment;
    private DateTime _createdAt = DateTime.UtcNow;

    public OrderBuilder ForCustomer(User customer)
    {
        _customer = customer;
        return this;
    }

    public OrderBuilder FromRestaurant(Restaurant restaurant)
    {
        _restaurant = restaurant;
        return this;
    }

    public OrderBuilder AddItem(Dish dish, int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        }

        _items.Add((dish, quantity));
        return this;
    }

    public OrderBuilder WithItems(IEnumerable<(Dish Dish, int Quantity)> items)
    {
        foreach (var (dish, quantity) in items)
        {
            AddItem(dish, quantity);
        }

        return this;
    }

    public OrderBuilder DeliverTo(string address, GeoPoint location)
    {
        _deliveryAddress = address;
        _deliveryLocation = location;
        return this;
    }

    public OrderBuilder WithDelivery(DeliveryType deliveryType)
    {
        _deliveryType = deliveryType;
        return this;
    }

    public OrderBuilder PayWith(PaymentType paymentType)
    {
        _paymentType = paymentType;
        return this;
    }

    public OrderBuilder WithComment(string? comment)
    {
        _comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        return this;
    }

    public OrderBuilder At(DateTime createdAtUtc)
    {
        _createdAt = createdAtUtc;
        return this;
    }

    public Order Build()
    {
        var customer = _customer ?? throw new InvalidOperationException("Customer is required.");
        var restaurant = _restaurant ?? throw new InvalidOperationException("Restaurant is required.");
        var deliveryType = _deliveryType ?? throw new InvalidOperationException("Delivery type is required.");
        var paymentType = _paymentType ?? throw new InvalidOperationException("Payment type is required.");

        if (_items.Count == 0)
        {
            throw new InvalidOperationException("At least one item is required.");
        }

        if (_items.Any(i => i.Dish.RestaurantId != restaurant.Id))
        {
            throw new InvalidOperationException("All dishes must belong to the selected restaurant.");
        }

        var isPickup = deliveryType == DeliveryType.Pickup;

        var order = new Order
        {
            CustomerId = customer.Id,
            RestaurantId = restaurant.Id,
            DeliveryType = deliveryType,
            PaymentType = paymentType,
            DeliveryAddress = isPickup ? null : _deliveryAddress,
            DeliveryLatitude = isPickup ? null : _deliveryLocation?.Latitude,
            DeliveryLongitude = isPickup ? null : _deliveryLocation?.Longitude,
            Comment = _comment,
            CreatedAt = _createdAt,
            EstimatedDeliveryAt = _createdAt.AddMinutes(restaurant.AvgDeliveryMinutes)
        };

        foreach (var group in _items.GroupBy(i => i.Dish.Id))
        {
            var dish = group.First().Dish;
            order.Items.Add(new OrderItem
            {
                OrderId = order.Id,
                DishId = dish.Id,
                DishName = dish.Name,
                UnitPrice = dish.Price,
                Quantity = group.Sum(i => i.Quantity)
            });
        }

        order.RecalculateTotal();
        return order;
    }
}
