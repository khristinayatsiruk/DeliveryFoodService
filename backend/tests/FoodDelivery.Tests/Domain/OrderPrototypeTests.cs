using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Tests.Support;

namespace FoodDelivery.Tests.Domain;

public class OrderPrototypeTests
{
    [Fact]
    public void Clone_CreatesIndependentDraftWithSameContent()
    {
        var original = TestData.PlacedOrder(DeliveryType.Express, PaymentType.Online);
        original.Accept();

        var copy = original.Clone();

        Assert.NotEqual(original.Id, copy.Id);
        Assert.Equal(OrderStatus.Created, copy.Status);
        Assert.Empty(copy.StatusHistory);
        Assert.Null(copy.CourierId);
        Assert.Equal(original.DeliveryType, copy.DeliveryType);
        Assert.Equal(original.DeliveryAddress, copy.DeliveryAddress);
        Assert.Equal(original.Subtotal, copy.Subtotal);
        Assert.All(copy.Items, i => Assert.Equal(copy.Id, i.OrderId));
    }

    [Fact]
    public void Clone_CopiesItemsDeeply()
    {
        var original = TestData.PlacedOrder();
        var copy = original.Clone();

        copy.Items[0].Quantity = 10;

        Assert.NotSame(original.Items[0], copy.Items[0]);
        Assert.Equal(2, original.Items[0].Quantity);
    }

    [Fact]
    public void RefreshItemPrices_UpdatesDraftToCurrentMenu()
    {
        var copy = TestData.PlacedOrder().Clone();
        var item = copy.Items[0];
        var current = new Dish { Name = "Борщ з пампушками", Price = 150 };

        copy.RefreshItemPrices(new Dictionary<Guid, Dish> { [item.DishId] = current });

        Assert.Equal(150, item.UnitPrice);
        Assert.Equal("Борщ з пампушками", item.DishName);
        Assert.Equal(300, copy.Subtotal);
    }

    [Fact]
    public void RefreshItemPrices_IsForbiddenForPlacedOrder()
    {
        var order = TestData.PlacedOrder();

        Assert.Throws<DomainException>(() => order.RefreshItemPrices(new Dictionary<Guid, Dish>()));
    }
}
