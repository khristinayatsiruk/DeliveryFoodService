using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Repositories;

public sealed class FavoriteRepository : IFavoriteRepository
{
    private readonly FoodDeliveryDbContext _context;

    public FavoriteRepository(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public Task<FavoriteRestaurant?> GetAsync(Guid userId, Guid restaurantId, CancellationToken cancellationToken = default) =>
        _context.FavoriteRestaurants.FirstOrDefaultAsync(f => f.UserId == userId && f.RestaurantId == restaurantId, cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetRestaurantIdsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await _context.FavoriteRestaurants
            .Where(f => f.UserId == userId && f.Restaurant!.IsActive)
            .OrderBy(f => f.CreatedAt)
            .Select(f => f.RestaurantId)
            .ToListAsync(cancellationToken);

    public void Add(FavoriteRestaurant favorite) => _context.FavoriteRestaurants.Add(favorite);

    public void Remove(FavoriteRestaurant favorite) => _context.FavoriteRestaurants.Remove(favorite);
}
