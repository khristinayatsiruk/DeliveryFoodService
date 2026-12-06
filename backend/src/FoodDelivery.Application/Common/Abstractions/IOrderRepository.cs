using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Common.Abstractions;

public interface IOrderRepository
{
    Task<Order?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Order?> GetWithItemsAsync(Guid id, CancellationToken cancellationToken = default);
    void Add(Order order);
}
