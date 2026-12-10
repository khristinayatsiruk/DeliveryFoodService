using FoodDelivery.Application.Delivery.Couriers;
using FoodDelivery.Application.Delivery.Tracking;
using FoodDelivery.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Queries;

public sealed class TrackingQueries : ITrackingQueries
{
    private readonly FoodDeliveryDbContext _context;

    public TrackingQueries(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public async Task<TrackingSnapshot?> GetSnapshotAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var row = await _context.Orders.AsNoTracking()
            .Where(o => o.Id == orderId)
            .Select(o => new
            {
                o.Id,
                o.CustomerId,
                o.Status,
                o.DeliveryType,
                RestaurantName = o.Restaurant!.Name,
                RestaurantLatitude = o.Restaurant.Latitude,
                RestaurantLongitude = o.Restaurant.Longitude,
                o.DeliveryAddress,
                o.DeliveryLatitude,
                o.DeliveryLongitude,
                o.EstimatedDeliveryAt,
                Courier = o.Courier == null ? null : new
                {
                    o.Courier.Id,
                    o.Courier.User!.FullName,
                    o.Courier.User.Phone,
                    o.Courier.Vehicle,
                    o.Courier.CurrentLatitude,
                    o.Courier.CurrentLongitude
                }
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        var traveled = await _context.DeliveryTracking.AsNoTracking()
            .Where(t => t.OrderId == orderId)
            .OrderBy(t => t.Id)
            .Select(t => new GeoPointDto(t.Latitude, t.Longitude))
            .ToListAsync(cancellationToken);

        var courier = row.Courier is null
            ? null
            : new TrackingCourierDto(row.Courier.Id, row.Courier.FullName, row.Courier.Phone, row.Courier.Vehicle.ToString(),
                row.Courier.CurrentLatitude, row.Courier.CurrentLongitude);

        return new TrackingSnapshot(
            row.Id,
            row.CustomerId,
            row.Status.ToString(),
            row.DeliveryType.ToString(),
            row.RestaurantName,
            row.RestaurantLatitude,
            row.RestaurantLongitude,
            row.DeliveryAddress,
            row.DeliveryLatitude,
            row.DeliveryLongitude,
            row.EstimatedDeliveryAt,
            courier,
            traveled);
    }

    public async Task<IReadOnlyList<CourierDto>> GetCouriersAsync(CancellationToken cancellationToken = default) =>
        await Project(_context.Couriers.AsNoTracking().OrderBy(c => c.User!.FullName)).ToListAsync(cancellationToken);

    public Task<CourierDto?> GetCourierAsync(Guid courierId, CancellationToken cancellationToken = default) =>
        Project(_context.Couriers.AsNoTracking().Where(c => c.Id == courierId)).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetDeliveringOrderIdsAsync(CancellationToken cancellationToken = default) =>
        await _context.Orders.AsNoTracking()
            .Where(o => o.Status == OrderStatus.Delivering && o.CourierId != null)
            .Select(o => o.Id)
            .ToListAsync(cancellationToken);

    private static IQueryable<CourierDto> Project(IQueryable<Domain.Entities.Courier> couriers) =>
        couriers.Select(c => new CourierDto(
            c.Id,
            c.UserId,
            c.User!.FullName,
            c.User.Email,
            c.User.Phone,
            c.Vehicle.ToString(),
            c.IsAvailable,
            c.CurrentLatitude,
            c.CurrentLongitude,
            c.Orders.Where(o => o.Status == OrderStatus.Delivering).Select(o => (Guid?)o.Id).FirstOrDefault(),
            c.Orders.Count(o => o.Status == OrderStatus.Delivered)));
}
