using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Common.Models;
using FoodDelivery.Domain.Enums;

namespace FoodDelivery.Application.Orders;

public sealed class OrderService : IOrderService
{
    private readonly IOrderRepository _orders;
    private readonly IOrderQueries _queries;
    private readonly IOrderCancellation _cancellation;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public OrderService(
        IOrderRepository orders,
        IOrderQueries queries,
        IOrderCancellation cancellation,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _orders = orders;
        _queries = queries;
        _cancellation = cancellation;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public Task<PagedResult<OrderSummaryDto>> GetMyOrdersAsync(OrderStatus? status, PageRequest page, CancellationToken cancellationToken = default)
    {
        EnsureAuthenticated();
        return _queries.SearchAsync(new OrderFilter
        {
            CustomerId = _currentUser.Id,
            Status = status,
            Page = page.Page,
            PageSize = page.PageSize
        }, cancellationToken);
    }

    public async Task<OrderDetailsDto> GetMyOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        EnsureAuthenticated();
        var details = await LoadDetailsAsync(orderId, cancellationToken);
        return details.CustomerId == _currentUser.Id ? details : throw new NotFoundException("Order not found.");
    }

    public async Task<OrderDetailsDto> CancelMyOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        EnsureAuthenticated();

        var order = await _orders.GetForUpdateAsync(orderId, cancellationToken);
        if (order is null || order.CustomerId != _currentUser.Id)
        {
            throw new NotFoundException("Order not found.");
        }

        await _cancellation.CancelAsync(order, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await LoadDetailsAsync(order.Id, cancellationToken);
    }

    private async Task<OrderDetailsDto> LoadDetailsAsync(Guid orderId, CancellationToken cancellationToken) =>
        await _queries.GetDetailsAsync(orderId, cancellationToken)
        ?? throw new NotFoundException("Order not found.");

    private void EnsureAuthenticated()
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException("Authentication is required.");
        }
    }
}
