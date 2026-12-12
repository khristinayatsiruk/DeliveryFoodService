using FoodDelivery.Application.Common.Models;
using FoodDelivery.Application.Orders;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Domain.Orders.States;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Infrastructure.Persistence.Queries;

public sealed class OrderQueries : IOrderQueries
{
    private readonly FoodDeliveryDbContext _context;

    public OrderQueries(FoodDeliveryDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderFilter filter, CancellationToken cancellationToken = default)
    {
        var page = new PageRequest(filter.Page, filter.PageSize);
        var orders = _context.Orders.AsNoTracking();

        return await ToPageAsync(orders, filter, page, cancellationToken);
    }

    public async Task<IReadOnlyList<OrderSummaryDto>> GetActiveAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var active = _context.Orders.AsNoTracking()
            .Where(o => o.CustomerId == customerId && o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled);
        var page = await ToPageAsync(active, new OrderFilter(), new PageRequest(1, PageRequest.MaxPageSize), cancellationToken);
        return page.Items;
    }

    private static async Task<PagedResult<OrderSummaryDto>> ToPageAsync(
        IQueryable<Order> orders,
        OrderFilter filter,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        if (filter.CustomerId is { } customerId)
        {
            orders = orders.Where(o => o.CustomerId == customerId);
        }

        if (filter.RestaurantId is { } restaurantId)
        {
            orders = orders.Where(o => o.RestaurantId == restaurantId);
        }

        if (filter.Status is { } status)
        {
            orders = orders.Where(o => o.Status == status);
        }

        var total = await orders.CountAsync(cancellationToken);
        var rows = await orders
            .OrderByDescending(o => o.CreatedAt)
            .Skip(page.Skip)
            .Take(page.SafePageSize)
            .Select(o => new
            {
                o.Id,
                o.RestaurantId,
                RestaurantName = o.Restaurant!.Name,
                o.Status,
                o.DeliveryType,
                o.PaymentType,
                o.Total,
                ItemsCount = o.Items.Sum(i => i.Quantity),
                o.CreatedAt,
                o.EstimatedDeliveryAt,
                CustomerName = o.Customer!.FullName,
                CourierName = o.Courier == null ? null : o.Courier.User!.FullName
            })
            .ToListAsync(cancellationToken);

        var items = rows.Select(o => new OrderSummaryDto(
            o.Id,
            o.RestaurantId,
            o.RestaurantName,
            o.Status.ToString(),
            o.DeliveryType.ToString(),
            o.PaymentType.ToString(),
            o.Total,
            o.ItemsCount,
            o.CreatedAt,
            o.EstimatedDeliveryAt,
            o.CustomerName,
            o.CourierName)).ToList();

        return new PagedResult<OrderSummaryDto>(items, page.SafePage, page.SafePageSize, total);
    }

    public async Task<OrderDetailsDto?> GetDetailsAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .Include(o => o.Restaurant)
            .Include(o => o.Customer)
            .Include(o => o.Payment)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return null;
        }

        return new OrderDetailsDto(
            order.Id,
            order.CustomerId,
            order.Customer!.FullName,
            order.RestaurantId,
            order.Restaurant!.Name,
            order.CourierId,
            order.Status.ToString(),
            order.DeliveryType.ToString(),
            order.PaymentType.ToString(),
            order.Payment?.Status.ToString(),
            order.DeliveryAddress,
            order.DeliveryLatitude,
            order.DeliveryLongitude,
            order.Subtotal,
            order.DeliveryFee,
            order.Discount,
            order.BonusUsed,
            order.Total,
            order.Comment,
            order.CreatedAt,
            order.EstimatedDeliveryAt,
            OrderStateFactory.For(order.Status).CanBeCancelled,
            order.Items
                .OrderBy(i => i.DishName)
                .Select(i => new OrderItemDto(i.DishId, i.DishName, i.UnitPrice, i.Quantity, i.Total))
                .ToList(),
            order.StatusHistory
                .OrderBy(h => h.ChangedAt)
                .Select(h => new OrderStatusChangeDto(h.Status.ToString(), h.ChangedAt))
                .ToList());
    }
}
