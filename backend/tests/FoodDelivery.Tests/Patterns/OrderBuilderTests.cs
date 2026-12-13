using FoodDelivery.Application.Orders.Building;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Tests.Support;

namespace FoodDelivery.Tests.Patterns;

public class OrderBuilderTests
{
    [Fact]
    public void Build_AssemblesOrderAndMergesSameDishes()
    {
        var restaurant = TestData.Restaurant(avgDeliveryMinutes: 35);
        var borshch = TestData.Dish(restaurant, "Борщ", 120);
        var varenyky = TestData.Dish(restaurant, "Вареники", 95.5m);
        var createdAt = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        var order = new OrderBuilder()
            .ForCustomer(TestData.Customer())
            .FromRestaurant(restaurant)
            .AddItem(borshch, 1)
            .AddItem(varenyky, 2)
            .AddItem(borshch, 1)
            .WithDelivery(DeliveryType.Standard)
            .PayWith(PaymentType.Online)
            .DeliverTo("вул. Шевченка, 1", TestData.NearbyAddress)
            .WithComment("  без цибулі  ")
            .At(createdAt)
            .Build();

        Assert.Equal(2, order.Items.Count);
        Assert.Equal(2, order.Items.Single(i => i.DishId == borshch.Id).Quantity);
        Assert.Equal(431m, order.Subtotal);
        Assert.Equal("без цибулі", order.Comment);
        Assert.Equal(createdAt.AddMinutes(35), order.EstimatedDeliveryAt);
        Assert.Equal(TestData.NearbyAddress, order.DeliveryLocation);
    }

    [Fact]
    public void Build_PickupIgnoresDeliveryAddress()
    {
        var restaurant = TestData.Restaurant();

        var order = new OrderBuilder()
            .ForCustomer(TestData.Customer())
            .FromRestaurant(restaurant)
            .AddItem(TestData.Dish(restaurant, "Борщ", 120), 1)
            .WithDelivery(DeliveryType.Pickup)
            .PayWith(PaymentType.Cash)
            .DeliverTo("вул. Шевченка, 1", TestData.NearbyAddress)
            .Build();

        Assert.Null(order.DeliveryAddress);
        Assert.Null(order.DeliveryLocation);
    }

    [Fact]
    public void Build_RejectsDishFromAnotherRestaurant()
    {
        var restaurant = TestData.Restaurant();
        var foreignDish = TestData.Dish(TestData.Restaurant(), "Піца", 200);

        var builder = new OrderBuilder()
            .ForCustomer(TestData.Customer())
            .FromRestaurant(restaurant)
            .AddItem(foreignDish, 1)
            .WithDelivery(DeliveryType.Standard)
            .PayWith(PaymentType.Cash);

        var error = Assert.Throws<InvalidOperationException>(builder.Build);
        Assert.Equal("All dishes must belong to the selected restaurant.", error.Message);
    }

    [Fact]
    public void Build_RequiresMandatoryParts()
    {
        var restaurant = TestData.Restaurant();

        Assert.Throws<InvalidOperationException>(() => new OrderBuilder().FromRestaurant(restaurant).Build());
        Assert.Throws<InvalidOperationException>(() => new OrderBuilder()
            .ForCustomer(TestData.Customer())
            .FromRestaurant(restaurant)
            .WithDelivery(DeliveryType.Standard)
            .PayWith(PaymentType.Cash)
            .Build());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddItem_RejectsNonPositiveQuantity(int quantity)
    {
        var restaurant = TestData.Restaurant();

        Assert.Throws<ArgumentOutOfRangeException>(() => new OrderBuilder().AddItem(TestData.Dish(restaurant, "Борщ", 120), quantity));
    }
}
