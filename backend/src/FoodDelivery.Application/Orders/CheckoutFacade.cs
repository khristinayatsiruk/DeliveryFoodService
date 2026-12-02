using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Delivery;
using FoodDelivery.Application.Orders.Building;
using FoodDelivery.Application.Orders.Validation;
using FoodDelivery.Application.Payments;
using FoodDelivery.Application.Pricing;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using Microsoft.Extensions.Options;

namespace FoodDelivery.Application.Orders;

public sealed class CheckoutFacade : ICheckoutFacade
{
    private readonly ICartRepository _cart;
    private readonly IUserRepository _users;
    private readonly IOrderRepository _orders;
    private readonly IOrderQueries _queries;
    private readonly IBonusTransactionRepository _bonusTransactions;
    private readonly IOrderValidator _validator;
    private readonly IDeliveryStrategyFactory _deliveryStrategies;
    private readonly IPaymentStrategyFactory _paymentStrategies;
    private readonly IPriceCalculator _priceCalculator;
    private readonly IRestaurantClock _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly OrderingOptions _options;

    public CheckoutFacade(
        ICartRepository cart,
        IUserRepository users,
        IOrderRepository orders,
        IOrderQueries queries,
        IBonusTransactionRepository bonusTransactions,
        IOrderValidator validator,
        IDeliveryStrategyFactory deliveryStrategies,
        IPaymentStrategyFactory paymentStrategies,
        IPriceCalculator priceCalculator,
        IRestaurantClock clock,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IOptions<OrderingOptions> options)
    {
        _cart = cart;
        _users = users;
        _orders = orders;
        _queries = queries;
        _bonusTransactions = bonusTransactions;
        _validator = validator;
        _deliveryStrategies = deliveryStrategies;
        _paymentStrategies = paymentStrategies;
        _priceCalculator = priceCalculator;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _options = options.Value;
    }

    public async Task<CheckoutQuoteDto> QuoteAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
    {
        var draft = await PrepareAsync(request, cancellationToken);
        return ToQuote(draft);
    }

    public async Task<OrderDetailsDto> PlaceOrderAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
    {
        var draft = await PrepareAsync(request, cancellationToken);
        if (!draft.Validation.IsValid)
        {
            throw new BadRequestException(draft.Validation.Error!);
        }

        var order = draft.Order;
        order.ApplyPricing(
            draft.Price.DeliveryFee,
            draft.Price.Discount,
            draft.Price.BonusUsed,
            order.CreatedAt.Add(draft.Delivery.EstimatedTime));
        order.Place();

        order.Payment = await _paymentStrategies.Create(order.PaymentType).PayAsync(order, cancellationToken);

        RedeemBonus(draft.Customer, order);
        _orders.Add(order);
        _cart.RemoveRange(draft.CartItems);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await _queries.GetDetailsAsync(order.Id, cancellationToken)
            ?? throw new NotFoundException("Order not found.");
    }

    private async Task<CheckoutDraft> PrepareAsync(CheckoutRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException("Authentication is required.");
        }

        var cartItems = await _cart.GetItemsAsync(_currentUser.Id, cancellationToken);
        if (cartItems.Count == 0)
        {
            throw new BadRequestException("Cart is empty.");
        }

        var customer = await _users.GetWithAddressesAsync(_currentUser.Id, cancellationToken)
            ?? throw new NotFoundException("User not found.");
        var restaurant = cartItems[0].Dish!.Restaurant!;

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
            order,
            restaurant,
            cartItems.Select(i => i.Dish!).ToList(),
            _clock.LocalTimeNow(),
            _options.MaxDeliveryDistanceKm));

        var deliveryContext = new DeliveryContext(restaurant, order.DeliveryLocation);
        var delivery = _deliveryStrategies.Create(request.DeliveryType).Quote(deliveryContext);

        var price = _priceCalculator.Calculate(new PriceContext(
            order.CalculateSubtotal(),
            delivery.Fee,
            customer.LoyaltyCard,
            customer.BonusBalance,
            request.UseBonus));

        return new CheckoutDraft(order, customer, restaurant, cartItems, validation, deliveryContext, delivery, price);
    }

    private void RedeemBonus(User customer, Order order)
    {
        if (order.BonusUsed <= 0)
        {
            return;
        }

        customer.BonusBalance -= order.BonusUsed;
        _bonusTransactions.Add(new BonusTransaction
        {
            UserId = customer.Id,
            OrderId = order.Id,
            Amount = -order.BonusUsed,
            Type = BonusTransactionType.Redemption
        });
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

    private static CheckoutQuoteDto ToQuote(CheckoutDraft draft) => new(
        draft.Restaurant.Id,
        draft.Restaurant.Name,
        draft.Order.DeliveryType.ToString(),
        Math.Round(draft.DeliveryContext.DistanceKm, 1),
        draft.Price.Subtotal,
        draft.Price.DeliveryFee,
        draft.Price.Discount,
        draft.Price.BonusUsed,
        draft.Price.Total,
        (int)Math.Round(draft.Delivery.EstimatedTime.TotalMinutes),
        draft.Customer.BonusBalance,
        draft.Price.Adjustments.Select(a => new PriceAdjustmentDto(a.Code, a.Description, a.Amount)).ToList(),
        draft.Validation.IsValid,
        draft.Validation.Error);

    private sealed record CheckoutDraft(
        Order Order,
        User Customer,
        Restaurant Restaurant,
        List<CartItem> CartItems,
        OrderValidationResult Validation,
        DeliveryContext DeliveryContext,
        DeliveryQuote Delivery,
        PriceBreakdown Price);
}
