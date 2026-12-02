using FoodDelivery.Application.Delivery;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FoodDelivery.Infrastructure.Delivery;

public sealed class DeliveryTariffProvider : IDeliveryTariffProvider
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly object _sync = new();
    private IReadOnlyDictionary<DeliveryType, DeliveryTariff>? _tariffs;

    public DeliveryTariffProvider(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public DeliveryTariff GetTariff(DeliveryType deliveryType) =>
        Load().TryGetValue(deliveryType, out var tariff)
            ? tariff
            : throw new InvalidOperationException($"Tariff for '{deliveryType}' delivery is not configured.");

    public IReadOnlyList<DeliveryTariff> GetAll() => Load().Values.OrderBy(t => t.DeliveryType).ToList();

    public void Invalidate()
    {
        lock (_sync)
        {
            _tariffs = null;
        }
    }

    private IReadOnlyDictionary<DeliveryType, DeliveryTariff> Load()
    {
        var cached = _tariffs;
        if (cached is not null)
        {
            return cached;
        }

        lock (_sync)
        {
            if (_tariffs is not null)
            {
                return _tariffs;
            }

            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<FoodDeliveryDbContext>();
            _tariffs = context.DeliveryTariffs.AsNoTracking().ToDictionary(t => t.DeliveryType);
            return _tariffs;
        }
    }
}
