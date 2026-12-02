using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Common.Models;

namespace FoodDelivery.Application.Orders;

public sealed class AdminOrderService : IAdminOrderService
{
    private readonly IOrderRepository _orders;
    private readonly IOrderQueries _queries;
    private readonly IOrderCancellation _cancellation;
    private readonly IUnitOfWork _unitOfWork;

    public AdminOrderService(IOrderRepository orders, IOrderQueries queries, IOrderCancellation cancellation, IUnitOfWork unitOfWork)
    {
        _orders = orders;
        _queries = queries;
        _cancellation = cancellation;
        _unitOfWork = unitOfWork;
    }

    public Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderFilter filter, CancellationToken cancellationToken = default) =>
        _queries.SearchAsync(filter, cancellationToken);

    public async Task<OrderDetailsDto> GetAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        await _queries.GetDetailsAsync(orderId, cancellationToken)
        ?? throw new NotFoundException("Order not found.");

    public async Task<OrderDetailsDto> ChangeStatusAsync(Guid orderId, OrderAction action, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetForUpdateAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("Order not found.");

        switch (action)
        {
            case OrderAction.Accept:
                order.Accept();
                break;
            case OrderAction.StartPreparing:
                order.StartPreparing();
                break;
            case OrderAction.MarkDelivered:
                order.MarkDelivered();
                break;
            case OrderAction.Cancel:
                await _cancellation.CancelAsync(order, cancellationToken);
                break;
            default:
                throw new BadRequestException("Unknown action.");
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetAsync(order.Id, cancellationToken);
    }
}
