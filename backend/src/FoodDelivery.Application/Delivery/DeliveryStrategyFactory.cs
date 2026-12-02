using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Delivery;

public interface IDeliveryStrategyFactory
{
    IDeliveryStrategy Create(DeliveryType deliveryType);
}

public sealed class DeliveryStrategyFactory : IDeliveryStrategyFactory
{
    private readonly IDeliveryTariffProvider _tariffs;

    public DeliveryStrategyFactory(IDeliveryTariffProvider tariffs)
    {
        _tariffs = tariffs;
    }

    public IDeliveryStrategy Create(DeliveryType deliveryType) => deliveryType switch
    {
        DeliveryType.Standard => new StandardDeliveryStrategy(_tariffs),
        DeliveryType.Express => new ExpressDeliveryStrategy(_tariffs),
        DeliveryType.Pickup => new PickupStrategy(),
        _ => throw new ArgumentOutOfRangeException(nameof(deliveryType), deliveryType, "Unknown delivery type.")
    };
}
