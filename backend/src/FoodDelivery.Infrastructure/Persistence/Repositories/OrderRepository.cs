using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly FoodDeliveryDbContext _context;

    public OrderRepository(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public Task<Order?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Orders
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .Include(o => o.Payment)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public Task<Order?> GetWithItemsAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public void Add(Order order) => _context.Orders.Add(order);
}
