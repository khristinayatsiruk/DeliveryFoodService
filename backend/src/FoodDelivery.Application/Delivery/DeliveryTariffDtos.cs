using System.ComponentModel.DataAnnotations;
using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Delivery;

public sealed record DeliveryTariffDto(string DeliveryType, decimal BaseFee, decimal PerKmFee, int ExtraMinutes)
{
    public static DeliveryTariffDto From(DeliveryTariff tariff) =>
        new(tariff.DeliveryType.ToString(), tariff.BaseFee, tariff.PerKmFee, tariff.ExtraMinutes);
}

public sealed record UpdateDeliveryTariffRequest(
    [Range(0, 10000)] decimal BaseFee,
    [Range(0, 1000)] decimal PerKmFee,
    [Range(-60, 240)] int ExtraMinutes);
