using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Events;
using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private const int MaxDispatchRounds = 5;

    private readonly FoodDeliveryDbContext _context;
    private readonly IOrderEventPublisher _publisher;

    public UnitOfWork(FoodDeliveryDbContext context, IOrderEventPublisher publisher)
    {
        _context = context;
        _publisher = publisher;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var affected = 0;

        for (var round = 0; round < MaxDispatchRounds; round++)
        {
            var events = _context.ChangeTracker
                .Entries<Order>()
                .SelectMany(entry => entry.Entity.DequeueEvents())
                .ToList();

            affected += await _context.SaveChangesAsync(cancellationToken);

            foreach (var change in events)
            {
                await _publisher.PublishAsync(change, cancellationToken);
            }

            if (events.Count == 0 || !_context.ChangeTracker.HasChanges())
            {
                break;
            }
        }

        return affected;
    }
}
