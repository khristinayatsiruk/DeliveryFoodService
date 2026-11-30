using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Repositories;

public sealed class RestaurantRepository : IRestaurantRepository
{
    private readonly FoodDeliveryDbContext _context;

    public RestaurantRepository(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public Task<Restaurant?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Restaurants.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Restaurant?> GetWithCategoriesAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Restaurants.Include(r => r.Categories).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Restaurant?> GetWithReviewsAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Restaurants.Include(r => r.Reviews).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public void Add(Restaurant restaurant) => _context.Restaurants.Add(restaurant);
}

public sealed class DishRepository : IDishRepository
{
    private readonly FoodDeliveryDbContext _context;

    public DishRepository(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public Task<Dish?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Dishes.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task<Dish?> GetWithRestaurantAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Dishes.Include(d => d.Restaurant).FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Dish>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        return await _context.Dishes.Where(d => idList.Contains(d.Id)).ToListAsync(cancellationToken);
    }

    public Task<bool> IsUsedInOrdersAsync(Guid dishId, CancellationToken cancellationToken = default) =>
        _context.OrderItems.AnyAsync(i => i.DishId == dishId, cancellationToken);

    public Task<bool> CategoryHasDishesAsync(Guid categoryId, CancellationToken cancellationToken = default) =>
        _context.Dishes.AnyAsync(d => d.CategoryId == categoryId, cancellationToken);

    public void Add(Dish dish) => _context.Dishes.Add(dish);

    public void Remove(Dish dish) => _context.Dishes.Remove(dish);
}

public sealed class OrderReadRepository : IOrderReadRepository
{
    private readonly FoodDeliveryDbContext _context;

    public OrderReadRepository(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
}
