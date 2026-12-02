using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Delivery;

public abstract class TariffDeliveryStrategy : IDeliveryStrategy
{
    private readonly IDeliveryTariffProvider _tariffs;

    protected TariffDeliveryStrategy(IDeliveryTariffProvider tariffs)
    {
        _tariffs = tariffs;
    }

    public abstract DeliveryType Type { get; }

    public virtual decimal CalculateFee(DeliveryContext context)
    {
        var tariff = _tariffs.GetTariff(Type);
        var fee = tariff.BaseFee + tariff.PerKmFee * (decimal)Math.Ceiling(context.DistanceKm);
        return Math.Round(fee, 2);
    }

    public virtual TimeSpan EstimateTime(DeliveryContext context)
    {
        var tariff = _tariffs.GetTariff(Type);
        var minutes = context.Restaurant.AvgDeliveryMinutes + tariff.ExtraMinutes;
        return TimeSpan.FromMinutes(Math.Max(MinimumMinutes, minutes));
    }

    protected virtual int MinimumMinutes => 15;
}

public sealed class StandardDeliveryStrategy : TariffDeliveryStrategy
{
    public StandardDeliveryStrategy(IDeliveryTariffProvider tariffs) : base(tariffs) { }

    public override DeliveryType Type => DeliveryType.Standard;
}

public sealed class ExpressDeliveryStrategy : TariffDeliveryStrategy
{
    public ExpressDeliveryStrategy(IDeliveryTariffProvider tariffs) : base(tariffs) { }

    public override DeliveryType Type => DeliveryType.Express;

    protected override int MinimumMinutes => 20;
}

public sealed class PickupStrategy : IDeliveryStrategy
{
    private const int PreparationShareOfDeliveryTime = 2;

    public DeliveryType Type => DeliveryType.Pickup;

    public decimal CalculateFee(DeliveryContext context) => 0m;

    public TimeSpan EstimateTime(DeliveryContext context) =>
        TimeSpan.FromMinutes(Math.Max(10, context.Restaurant.AvgDeliveryMinutes / PreparationShareOfDeliveryTime));
}
