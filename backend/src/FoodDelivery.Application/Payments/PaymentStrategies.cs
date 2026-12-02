using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Payments;

public sealed class OnlinePaymentStrategy : IPaymentStrategy
{
    private readonly IPaymentGateway _gateway;

    public OnlinePaymentStrategy(IPaymentGateway gateway)
    {
        _gateway = gateway;
    }

    public PaymentType Type => PaymentType.Online;

    public async Task<Payment> PayAsync(Order order, CancellationToken cancellationToken = default)
    {
        var payment = new Payment { OrderId = order.Id, Method = Type, Amount = order.Total };

        if (order.Total == 0)
        {
            payment.MarkPaid(null, DateTime.UtcNow);
            return payment;
        }

        var result = await _gateway.ChargeAsync(order.Total, order.Id.ToString(), $"Order {order.Id}", cancellationToken);
        if (!result.Success)
        {
            throw new BadRequestException($"Payment was declined: {result.Error}");
        }

        payment.MarkPaid(result.TransactionId, DateTime.UtcNow);
        return payment;
    }

    public async Task RefundAsync(Payment payment, CancellationToken cancellationToken = default)
    {
        if (payment.Status != PaymentStatus.Paid)
        {
            return;
        }

        if (payment.TransactionRef is { } transactionRef)
        {
            var result = await _gateway.RefundAsync(transactionRef, payment.Amount, cancellationToken);
            if (!result.Success)
            {
                throw new BadRequestException($"Refund failed: {result.Error}");
            }
        }

        payment.MarkRefunded();
    }
}

public sealed class CashOnDeliveryStrategy : IPaymentStrategy
{
    public PaymentType Type => PaymentType.Cash;

    public Task<Payment> PayAsync(Order order, CancellationToken cancellationToken = default) =>
        Task.FromResult(new Payment { OrderId = order.Id, Method = Type, Amount = order.Total });

    public Task RefundAsync(Payment payment, CancellationToken cancellationToken = default)
    {
        if (payment.Status == PaymentStatus.Pending)
        {
            payment.MarkCancelled();
        }

        return Task.CompletedTask;
    }
}
