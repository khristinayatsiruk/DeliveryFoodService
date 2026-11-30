using FoodDelivery.Application.Common.Models;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Orders;

public interface IOrderService
{
    Task<OrderDetailsDto> CheckoutAsync(CheckoutRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<OrderSummaryDto>> GetMyOrdersAsync(OrderStatus? status, PageRequest page, CancellationToken cancellationToken = default);
    Task<OrderDetailsDto> GetMyOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<OrderDetailsDto> CancelMyOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
}

public interface IAdminOrderService
{
    Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderFilter filter, CancellationToken cancellationToken = default);
    Task<OrderDetailsDto> GetAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<OrderDetailsDto> ChangeStatusAsync(Guid orderId, OrderAction action, CancellationToken cancellationToken = default);
}
