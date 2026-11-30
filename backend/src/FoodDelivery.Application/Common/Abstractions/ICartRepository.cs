using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Common.Abstractions;

public interface ICartRepository
{
    Task<List<CartItem>> GetItemsAsync(Guid userId, CancellationToken cancellationToken = default);
    void Add(CartItem item);
    void Remove(CartItem item);
    void RemoveRange(IEnumerable<CartItem> items);
}
