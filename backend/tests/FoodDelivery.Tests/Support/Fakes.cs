using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Delivery;
using FoodDelivery.Application.Events;
using FoodDelivery.Application.Payments;
using FoodDelivery.Application.Reports;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Domain.Orders.Events;

namespace FoodDelivery.Tests.Support;

public sealed class FakeTariffProvider : IDeliveryTariffProvider
{
    private readonly Dictionary<DeliveryType, DeliveryTariff> _tariffs = new()
    {
        [DeliveryType.Standard] = new DeliveryTariff { DeliveryType = DeliveryType.Standard, BaseFee = 39, PerKmFee = 8, ExtraMinutes = 0 },
        [DeliveryType.Express] = new DeliveryTariff { DeliveryType = DeliveryType.Express, BaseFee = 79, PerKmFee = 12, ExtraMinutes = -15 },
        [DeliveryType.Pickup] = new DeliveryTariff { DeliveryType = DeliveryType.Pickup }
    };

    public DeliveryTariff GetTariff(DeliveryType deliveryType) => _tariffs[deliveryType];

    public IReadOnlyList<DeliveryTariff> GetAll() => _tariffs.Values.ToList();

    public void Invalidate()
    {
    }
}

public sealed class FakePaymentGateway : IPaymentGateway
{
    public bool Decline { get; set; }
    public List<(string Action, decimal Amount, string Reference)> Calls { get; } = new();

    public Task<GatewayResult> ChargeAsync(decimal amount, string reference, string description, CancellationToken cancellationToken = default)
    {
        Calls.Add(("charge", amount, reference));
        return Task.FromResult(Decline
            ? new GatewayResult(false, null, "Card limit exceeded.")
            : new GatewayResult(true, $"tx-{reference}", null));
    }

    public Task<GatewayResult> RefundAsync(string transactionRef, decimal amount, CancellationToken cancellationToken = default)
    {
        Calls.Add(("refund", amount, transactionRef));
        return Task.FromResult(new GatewayResult(true, transactionRef, null));
    }
}

public sealed class UtcClock : IRestaurantClock
{
    private readonly DateTime _now;

    public UtcClock(DateTime nowUtc)
    {
        _now = nowUtc;
    }

    public TimeOnly LocalTimeNow() => TimeOnly.FromDateTime(_now);
    public DateOnly LocalToday() => DateOnly.FromDateTime(_now);
    public DateTime ToLocal(DateTime utc) => utc;
    public DateTime StartOfDayUtc(DateOnly localDate) => localDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
}

public sealed class InMemoryReportData : IReportDataSource
{
    public List<OrderFact> Orders { get; } = new();
    public List<RestaurantFact> Restaurants { get; } = new();
    public (DateTime From, DateTime To)? LastOrderQuery { get; private set; }

    public Task<IReadOnlyList<OrderFact>> GetOrdersAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        LastOrderQuery = (fromUtc, toUtc);
        return Task.FromResult<IReadOnlyList<OrderFact>>(Orders.Where(o => o.CreatedAtUtc >= fromUtc && o.CreatedAtUtc < toUtc).ToList());
    }

    public Task<IReadOnlyList<RestaurantFact>> GetRestaurantsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RestaurantFact>>(Restaurants);
}

public sealed class RecordingObserver : IOrderObserver
{
    private readonly List<string> _log;
    private readonly string _name;

    public RecordingObserver(string name, List<string> log)
    {
        _name = name;
        _log = log;
    }

    public Task OnStatusChangedAsync(OrderStatusChanged change, CancellationToken cancellationToken = default)
    {
        _log.Add($"{_name}:{change.NewStatus}");
        return Task.CompletedTask;
    }
}
