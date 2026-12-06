using FoodDelivery.Application.Common.Models;

namespace FoodDelivery.Application.Orders;

public interface IOrderQueries
{
    Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderFilter filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderSummaryDto>> GetActiveAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<OrderDetailsDto?> GetDetailsAsync(Guid orderId, CancellationToken cancellationToken = default);
}
