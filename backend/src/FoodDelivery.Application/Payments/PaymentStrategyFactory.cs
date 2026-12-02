using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Payments;

public interface IPaymentStrategyFactory
{
    IPaymentStrategy Create(PaymentType paymentType);
}

public sealed class PaymentStrategyFactory : IPaymentStrategyFactory
{
    private readonly IPaymentGateway _gateway;

    public PaymentStrategyFactory(IPaymentGateway gateway)
    {
        _gateway = gateway;
    }

    public IPaymentStrategy Create(PaymentType paymentType) => paymentType switch
    {
        PaymentType.Online => new OnlinePaymentStrategy(_gateway),
        PaymentType.Cash => new CashOnDeliveryStrategy(),
        _ => throw new ArgumentOutOfRangeException(nameof(paymentType), paymentType, "Unknown payment type.")
    };
}
