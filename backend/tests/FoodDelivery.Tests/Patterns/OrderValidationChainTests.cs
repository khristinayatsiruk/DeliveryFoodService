using FoodDelivery.Application.Orders.Building;
using FoodDelivery.Application.Orders.Validation;
using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Tests.Support;

namespace FoodDelivery.Tests.Patterns;

public class OrderValidationChainTests
{
    private static readonly TimeOnly Noon = new(12, 0);
    private readonly OrderValidator _validator = new();

    private static (Order Order, Restaurant Restaurant, List<Dish> Dishes) Scenario(
        decimal price = 120,
        int quantity = 2,
        DeliveryType delivery = DeliveryType.Standard,
        GeoPoint? destination = null)
    {
        var restaurant = TestData.Restaurant(minOrder: 200);
        var dish = TestData.Dish(restaurant, "Борщ", price);
        var order = new OrderBuilder()
            .ForCustomer(TestData.Customer())
            .FromRestaurant(restaurant)
            .AddItem(dish, quantity)
            .WithDelivery(delivery)
            .PayWith(PaymentType.Cash)
            .DeliverTo("вул. Шевченка, 1", destination ?? TestData.NearbyAddress)
            .Build();
        return (order, restaurant, new List<Dish> { dish });
    }

    private OrderValidationResult Validate((Order Order, Restaurant Restaurant, List<Dish> Dishes) s, TimeOnly? time = null) =>
        _validator.Validate(new OrderValidationContext(s.Order, s.Restaurant, s.Dishes, time ?? Noon, 15));

    [Fact]
    public void ValidOrder_PassesWholeChain()
    {
        var result = Validate(Scenario());

        Assert.True(result.IsValid);
        Assert.Null(result.Error);
    }

    [Fact]
    public void ClosedRestaurant_StopsChainAtFirstHandler()
    {
        var scenario = Scenario(quantity: 1);

        var result = Validate(scenario, new TimeOnly(23, 0));

        Assert.False(result.IsValid);
        Assert.StartsWith("Restaurant is closed now.", result.Error);
    }

    [Fact]
    public void InactiveRestaurant_IsRejected()
    {
        var scenario = Scenario();
        scenario.Restaurant.IsActive = false;

        Assert.Equal("Restaurant is not accepting orders.", Validate(scenario).Error);
    }

    [Fact]
    public void UnavailableDish_IsReportedByName()
    {
        var scenario = Scenario();
        scenario.Dishes[0].IsAvailable = false;

        Assert.Equal("Some dishes are no longer available: Борщ.", Validate(scenario).Error);
    }

    [Fact]
    public void SubtotalBelowMinimum_IsRejected()
    {
        var result = Validate(Scenario(quantity: 1));

        Assert.Equal("Minimum order amount is 200 UAH, current subtotal is 120 UAH.", result.Error);
    }

    [Fact]
    public void AddressOutsideZone_IsRejected()
    {
        var result = Validate(Scenario(destination: TestData.Kyiv));

        Assert.False(result.IsValid);
        Assert.StartsWith("Address is outside the delivery zone", result.Error);
    }

    [Fact]
    public void Pickup_SkipsAddressCheck()
    {
        var result = Validate(Scenario(delivery: DeliveryType.Pickup, destination: TestData.Kyiv));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Handlers_CanBeLinkedManually()
    {
        var head = new MinOrderAmountHandler();
        head.SetNext(new DeliveryAddressHandler());
        var scenario = Scenario(destination: TestData.Kyiv);

        var result = head.Handle(new OrderValidationContext(scenario.Order, scenario.Restaurant, scenario.Dishes, Noon, 15));

        Assert.StartsWith("Address is outside", result.Error);
    }
}
