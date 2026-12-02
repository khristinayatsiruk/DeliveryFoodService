using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Delivery;

public interface IDeliveryTariffProvider
{
    DeliveryTariff GetTariff(DeliveryType deliveryType);
    IReadOnlyList<DeliveryTariff> GetAll();
    void Invalidate();
}
