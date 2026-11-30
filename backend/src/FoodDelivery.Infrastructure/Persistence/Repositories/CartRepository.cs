using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Repositories;

public sealed class CartRepository : ICartRepository
{
    private readonly FoodDeliveryDbContext _context;

    public CartRepository(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public Task<List<CartItem>> GetItemsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _context.CartItems
            .Include(i => i.Dish)
            .ThenInclude(d => d!.Restaurant)
            .Where(i => i.UserId == userId)
            .ToListAsync(cancellationToken);

    public void Add(CartItem item) => _context.CartItems.Add(item);

    public void Remove(CartItem item) => _context.CartItems.Remove(item);

    public void RemoveRange(IEnumerable<CartItem> items) => _context.CartItems.RemoveRange(items);
}
