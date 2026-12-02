using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Payments;

public interface IPaymentStrategy
{
    PaymentType Type { get; }
    Task<Payment> PayAsync(Order order, CancellationToken cancellationToken = default);
    Task RefundAsync(Payment payment, CancellationToken cancellationToken = default);
}
