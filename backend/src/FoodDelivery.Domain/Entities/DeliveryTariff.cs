using FoodDelivery.Domain.Common;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Domain.Entities;

public class DeliveryTariff : Entity
{
    public DeliveryType DeliveryType { get; set; }
    public decimal BaseFee { get; set; }
    public decimal PerKmFee { get; set; }
    public int ExtraMinutes { get; set; }
}
