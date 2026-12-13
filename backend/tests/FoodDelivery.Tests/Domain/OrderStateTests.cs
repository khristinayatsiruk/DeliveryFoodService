using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Tests.Support;

namespace FoodDelivery.Tests.Domain;

public class OrderStateTests
{
    [Fact]
    public void Place_StartsLifecycleInCreatedStatus()
    {
        var order = TestData.PlacedOrder();

        Assert.Equal(OrderStatus.Created, order.Status);
        Assert.True(order.State.CanBeCancelled);
        Assert.Single(order.StatusHistory);
    }

    [Fact]
    public void FullDeliveryFlow_PassesThroughAllStatuses()
    {
        var order = TestData.PlacedOrder();
        var courierId = Guid.NewGuid();

        order.Accept();
        order.StartPreparing();
        order.StartDelivery(courierId);
        order.MarkDelivered();

        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Equal(courierId, order.CourierId);
        Assert.True(order.State.IsFinal);
        Assert.Equal(
            new[] { OrderStatus.Created, OrderStatus.Accepted, OrderStatus.Preparing, OrderStatus.Delivering, OrderStatus.Delivered },
            order.StatusHistory.Select(h => h.Status));
    }

    [Fact]
    public void Accept_TwiceIsRejected()
    {
        var order = TestData.PlacedOrder();
        order.Accept();

        var error = Assert.Throws<DomainException>(order.Accept);

        Assert.Contains("'Accepted'", error.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Cancel_IsAllowedBeforePreparing(int steps)
    {
        var order = TestData.PlacedOrder();
        if (steps > 0) order.Accept();

        order.Cancel();

        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void Cancel_IsRejectedWhilePreparing()
    {
        var order = TestData.PlacedOrder();
        order.Accept();
        order.StartPreparing();

        Assert.Throws<DomainException>(order.Cancel);
        Assert.Equal(OrderStatus.Preparing, order.Status);
    }

    [Fact]
    public void FinalStates_RejectAnyAction()
    {
        var order = TestData.PlacedOrder();
        order.Cancel();

        Assert.Throws<DomainException>(order.Accept);
        Assert.Throws<DomainException>(order.Cancel);
        Assert.Throws<DomainException>(order.MarkDelivered);
    }

    [Fact]
    public void Pickup_CannotBeHandedToCourier_ButCanBeCompletedDirectly()
    {
        var order = TestData.PlacedOrder(DeliveryType.Pickup);
        order.Accept();
        order.StartPreparing();

        Assert.Throws<DomainException>(() => order.StartDelivery(Guid.NewGuid()));

        order.MarkDelivered();
        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Null(order.CourierId);
    }

    [Fact]
    public void CourierOrder_CannotSkipDelivery()
    {
        var order = TestData.PlacedOrder(DeliveryType.Express);
        order.Accept();
        order.StartPreparing();

        Assert.Throws<DomainException>(order.MarkDelivered);
    }

    [Fact]
    public void Delivered_MarksPendingCashPaymentAsPaid()
    {
        var order = TestData.PlacedOrder();
        order.Payment = new Payment { OrderId = order.Id, Method = PaymentType.Cash, Amount = order.Total };
        order.Accept();
        order.StartPreparing();
        order.StartDelivery(Guid.NewGuid());

        order.MarkDelivered();

        Assert.Equal(PaymentStatus.Paid, order.Payment.Status);
        Assert.NotNull(order.Payment.PaidAt);
    }

    [Fact]
    public void Transitions_RaiseDomainEventsForObservers()
    {
        var order = TestData.PlacedOrder();
        order.Accept();

        var events = order.DequeueEvents();

        Assert.Equal(2, events.Count);
        Assert.Null(events[0].OldStatus);
        Assert.Equal(OrderStatus.Created, events[0].NewStatus);
        Assert.Equal(OrderStatus.Created, events[1].OldStatus);
        Assert.Equal(OrderStatus.Accepted, events[1].NewStatus);
        Assert.Empty(order.DequeueEvents());
    }

    [Fact]
    public void Place_CannotBeCalledTwice()
    {
        var order = TestData.PlacedOrder();

        Assert.Throws<DomainException>(order.Place);
    }

    [Fact]
    public void Place_RequiresItems()
    {
        var order = new Order { CustomerId = Guid.NewGuid(), RestaurantId = Guid.NewGuid() };

        Assert.Throws<DomainException>(order.Place);
    }
}
