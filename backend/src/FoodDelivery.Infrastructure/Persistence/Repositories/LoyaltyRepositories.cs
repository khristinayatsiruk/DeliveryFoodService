using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Repositories;

public sealed class BonusTransactionRepository : IBonusTransactionRepository
{
    private readonly FoodDeliveryDbContext _context;

    public BonusTransactionRepository(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public void Add(BonusTransaction transaction) => _context.BonusTransactions.Add(transaction);
}

public sealed class DeliveryTariffRepository : IDeliveryTariffRepository
{
    private readonly FoodDeliveryDbContext _context;

    public DeliveryTariffRepository(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public Task<DeliveryTariff?> GetAsync(DeliveryType deliveryType, CancellationToken cancellationToken = default) =>
        _context.DeliveryTariffs.FirstOrDefaultAsync(t => t.DeliveryType == deliveryType, cancellationToken);
}
