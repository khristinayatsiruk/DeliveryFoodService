using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Common.Abstractions;

public interface IBonusTransactionRepository
{
    void Add(BonusTransaction transaction);
}

public interface IDeliveryTariffRepository
{
    Task<DeliveryTariff?> GetAsync(DeliveryType deliveryType, CancellationToken cancellationToken = default);
}
