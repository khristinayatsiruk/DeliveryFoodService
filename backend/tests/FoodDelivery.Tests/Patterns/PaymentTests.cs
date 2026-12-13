using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Payments;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Infrastructure.Payments;
using FoodDelivery.Tests.Support;
using Microsoft.Extensions.Options;

namespace FoodDelivery.Tests.Patterns;

public class PaymentTests
{
    private readonly FakePaymentGateway _gateway = new();

    [Fact]
    public void Factory_ReturnsStrategyByPaymentType()
    {
        var factory = new PaymentStrategyFactory(_gateway);

        Assert.IsType<OnlinePaymentStrategy>(factory.Create(PaymentType.Online));
        Assert.IsType<CashOnDeliveryStrategy>(factory.Create(PaymentType.Cash));
    }

    [Fact]
    public async Task Online_ChargesGatewayAndMarksPaid()
    {
        var order = TestData.PlacedOrder(payment: PaymentType.Online);

        var payment = await new OnlinePaymentStrategy(_gateway).PayAsync(order);

        Assert.Equal(PaymentStatus.Paid, payment.Status);
        Assert.Equal($"tx-{order.Id}", payment.TransactionRef);
        Assert.Equal(("charge", order.Total, order.Id.ToString()), Assert.Single(_gateway.Calls));
    }

    [Fact]
    public async Task Online_DeclinedChargeThrows()
    {
        _gateway.Decline = true;
        var order = TestData.PlacedOrder(payment: PaymentType.Online);

        var error = await Assert.ThrowsAsync<BadRequestException>(() => new OnlinePaymentStrategy(_gateway).PayAsync(order));

        Assert.Equal("Payment was declined: Card limit exceeded.", error.Message);
    }

    [Fact]
    public async Task Online_FreeOrderSkipsGateway()
    {
        var order = TestData.PlacedOrder(payment: PaymentType.Online);
        order.ApplyPricing(0, 0, order.Subtotal, DateTime.UtcNow);

        var payment = await new OnlinePaymentStrategy(_gateway).PayAsync(order);

        Assert.Equal(PaymentStatus.Paid, payment.Status);
        Assert.Empty(_gateway.Calls);
    }

    [Fact]
    public async Task Online_RefundGoesThroughGateway()
    {
        var payment = new Payment { Method = PaymentType.Online, Amount = 250 };
        payment.MarkPaid("tx-1", DateTime.UtcNow);

        await new OnlinePaymentStrategy(_gateway).RefundAsync(payment);

        Assert.Equal(PaymentStatus.Refunded, payment.Status);
        Assert.Equal(("refund", 250m, "tx-1"), Assert.Single(_gateway.Calls));
    }

    [Fact]
    public async Task Cash_StaysPendingAndIsCancelledOnRefund()
    {
        var order = TestData.PlacedOrder();
        var strategy = new CashOnDeliveryStrategy();

        var payment = await strategy.PayAsync(order);
        Assert.Equal(PaymentStatus.Pending, payment.Status);

        await strategy.RefundAsync(payment);
        Assert.Equal(PaymentStatus.Cancelled, payment.Status);
    }

    [Fact]
    public async Task LiqPayAdapter_TranslatesGatewayCallsToLiqPayProtocol()
    {
        var gateway = new LiqPayGatewayAdapter(new FakeLiqPayClient(Options.Create(new FakeLiqPayOptions { DeclineAmountAbove = 1000 })));

        var charged = await gateway.ChargeAsync(499.99m, "order-1", "Order 1");
        var declined = await gateway.ChargeAsync(1500m, "order-2", "Order 2");
        var refunded = await gateway.RefundAsync(charged.TransactionId!, 499.99m);
        var refundedTwice = await gateway.RefundAsync(charged.TransactionId!, 499.99m);

        Assert.True(charged.Success);
        Assert.StartsWith("lp_", charged.TransactionId);
        Assert.False(declined.Success);
        Assert.Equal("Card limit exceeded.", declined.Error);
        Assert.True(refunded.Success);
        Assert.False(refundedTwice.Success);
    }
}
