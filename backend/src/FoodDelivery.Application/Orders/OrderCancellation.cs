using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Payments;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Orders;

public interface IOrderCancellation
{
    Task CancelAsync(Order order, CancellationToken cancellationToken = default);
}

public sealed class OrderCancellation : IOrderCancellation
{
    private readonly IPaymentStrategyFactory _paymentStrategies;
    private readonly IUserRepository _users;
    private readonly IBonusTransactionRepository _bonusTransactions;

    public OrderCancellation(
        IPaymentStrategyFactory paymentStrategies,
        IUserRepository users,
        IBonusTransactionRepository bonusTransactions)
    {
        _paymentStrategies = paymentStrategies;
        _users = users;
        _bonusTransactions = bonusTransactions;
    }

    public async Task CancelAsync(Order order, CancellationToken cancellationToken = default)
    {
        order.Cancel();

        if (order.Payment is { } payment)
        {
            await _paymentStrategies.Create(payment.Method).RefundAsync(payment, cancellationToken);
        }

        if (order.BonusUsed > 0 && await _users.GetByIdAsync(order.CustomerId, cancellationToken) is { } customer)
        {
            customer.BonusBalance += order.BonusUsed;
            _bonusTransactions.Add(new BonusTransaction
            {
                UserId = customer.Id,
                OrderId = order.Id,
                Amount = order.BonusUsed,
                Type = BonusTransactionType.Return
            });
        }
    }
}
