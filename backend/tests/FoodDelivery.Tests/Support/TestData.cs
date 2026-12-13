using FoodDelivery.Application.Orders.Building;
using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Tests.Support;

public static class TestData
{
    public static readonly GeoPoint RynokSquare = new(49.8419, 24.0315);
    public static readonly GeoPoint NearbyAddress = new(49.8380, 24.0230);
    public static readonly GeoPoint Kyiv = new(50.4501, 30.5234);

    public static User Customer(LoyaltyCardType card = LoyaltyCardType.Standard, decimal bonus = 0) => new()
    {
        Email = $"customer-{Guid.NewGuid():N}@test.local",
        FullName = "Test Customer",
        PasswordHash = "hash",
        Role = UserRole.Customer,
        LoyaltyCard = card,
        BonusBalance = bonus
    };

    public static Restaurant Restaurant(decimal minOrder = 100, int avgDeliveryMinutes = 40) => new()
    {
        Name = "Test Kitchen",
        Cuisine = Cuisine.Ukrainian,
        Address = "пл. Ринок, 1",
        Latitude = RynokSquare.Latitude,
        Longitude = RynokSquare.Longitude,
        MinOrderAmount = minOrder,
        AvgDeliveryMinutes = avgDeliveryMinutes,
        OpensAt = new TimeOnly(10, 0),
        ClosesAt = new TimeOnly(22, 0)
    };

    public static Dish Dish(Restaurant restaurant, string name, decimal price, bool available = true) => new()
    {
        RestaurantId = restaurant.Id,
        Name = name,
        Price = price,
        IsAvailable = available
    };

    public static Order PlacedOrder(DeliveryType delivery = DeliveryType.Standard, PaymentType payment = PaymentType.Cash)
    {
        var restaurant = Restaurant();
        var order = new OrderBuilder()
            .ForCustomer(Customer())
            .FromRestaurant(restaurant)
            .AddItem(Dish(restaurant, "Борщ", 120), 2)
            .WithDelivery(delivery)
            .PayWith(payment)
            .DeliverTo("вул. Шевченка, 1", NearbyAddress)
            .Build();
        order.Place();
        return order;
    }
}
