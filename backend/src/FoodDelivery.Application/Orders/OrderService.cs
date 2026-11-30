using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Common.Models;
using FoodDelivery.Application.Orders.Building;
using FoodDelivery.Application.Orders.Validation;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using Microsoft.Extensions.Options;

namespace FoodDelivery.Application.Orders;

public sealed class OrderService : IOrderService
{
    private readonly ICartRepository _cart;
    private readonly IUserRepository _users;
    private readonly IOrderRepository _orders;
    private readonly IOrderQueries _queries;
    private readonly IOrderValidator _validator;
    private readonly IRestaurantClock _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly OrderingOptions _options;

    public OrderService(
        ICartRepository cart,
        IUserRepository users,
        IOrderRepository orders,
        IOrderQueries queries,
        IOrderValidator validator,
        IRestaurantClock clock,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IOptions<OrderingOptions> options)
    {
        _cart = cart;
        _users = users;
        _orders = orders;
        _queries = queries;
        _validator = validator;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _options = options.Value;
    }

    public async Task<OrderDetailsDto> CheckoutAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
    {
        EnsureAuthenticated();

        var cartItems = await _cart.GetItemsAsync(_currentUser.Id, cancellationToken);
        if (cartItems.Count == 0)
        {
            throw new BadRequestException("Cart is empty.");
        }

        var customer = await _users.GetWithAddressesAsync(_currentUser.Id, cancellationToken)
            ?? throw new NotFoundException("User not found.");
        var restaurant = cartItems[0].Dish!.Restaurant!;
        var dishes = cartItems.Select(i => i.Dish!).ToList();

        var builder = new OrderBuilder()
            .ForCustomer(customer)
            .FromRestaurant(restaurant)
            .WithItems(cartItems.Select(i => (i.Dish!, i.Quantity)))
            .WithDelivery(request.DeliveryType)
            .PayWith(request.PaymentType)
            .WithComment(request.Comment);

        if (request.DeliveryType != DeliveryType.Pickup && ResolveAddress(customer, request.AddressId) is { } address)
        {
            builder.DeliverTo($"{address.Street}, {address.City}", address.Location);
        }

        var order = builder.Build();

        var validation = _validator.Validate(new OrderValidationContext(
            order, restaurant, dishes, _clock.LocalTimeNow(), _options.MaxDeliveryDistanceKm));

        if (!validation.IsValid)
        {
            throw new BadRequestException(validation.Error!);
        }

        order.Place();
        _orders.Add(order);
        _cart.RemoveRange(cartItems);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await LoadDetailsAsync(order.Id, cancellationToken);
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

        order.Cancel();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await LoadDetailsAsync(order.Id, cancellationToken);
    }

    private static Address? ResolveAddress(User customer, Guid? addressId)
    {
        if (addressId is { } id)
        {
            return customer.Addresses.FirstOrDefault(a => a.Id == id)
                ?? throw new NotFoundException("Address not found.");
        }

        return customer.Addresses.FirstOrDefault(a => a.IsDefault) ?? customer.Addresses.FirstOrDefault();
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
