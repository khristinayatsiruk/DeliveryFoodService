using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Repositories;

public sealed class CourierRepository : ICourierRepository
{
    private readonly FoodDeliveryDbContext _context;

    public CourierRepository(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public Task<Courier?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Couriers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Courier?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _context.Couriers.FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

    public Task<List<Courier>> GetAvailableAsync(CancellationToken cancellationToken = default) =>
        _context.Couriers.Where(c => c.IsAvailable).ToListAsync(cancellationToken);

    public void Add(Courier courier) => _context.Couriers.Add(courier);

    public void AddTrackingPoint(DeliveryTrackingPoint point) => _context.DeliveryTracking.Add(point);
}
