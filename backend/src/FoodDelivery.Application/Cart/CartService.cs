using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Domain.Entities;

namespace FoodDelivery.Application.Cart;

public sealed class CartService : ICartService
{
    private const int MaxQuantityPerDish = 50;

    private readonly ICartRepository _cart;
    private readonly IDishRepository _dishes;
    private readonly IOrderRepository _orders;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public CartService(ICartRepository cart, IDishRepository dishes, IOrderRepository orders, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _cart = cart;
        _dishes = dishes;
        _orders = orders;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<CartDto> GetAsync(CancellationToken cancellationToken = default) =>
        ToDto(await LoadItemsAsync(cancellationToken));

    public async Task<CartDto> AddItemAsync(AddCartItemRequest request, CancellationToken cancellationToken = default)
    {
        var items = await LoadItemsAsync(cancellationToken);

        var dish = await _dishes.GetWithRestaurantAsync(request.DishId, cancellationToken)
            ?? throw new NotFoundException("Dish not found.");

        if (!dish.IsAvailable || dish.Restaurant is not { IsActive: true })
        {
            throw new BadRequestException("This dish is not available right now.");
        }

        var otherRestaurantItems = items.Where(i => i.Dish!.RestaurantId != dish.RestaurantId).ToList();
        if (otherRestaurantItems.Count > 0)
        {
            if (!request.ReplaceCart)
            {
                throw new ConflictException("Cart contains dishes from another restaurant. Clear the cart or confirm replacement.");
            }

            _cart.RemoveRange(otherRestaurantItems);
            items.RemoveAll(otherRestaurantItems.Contains);
        }

        var existing = items.FirstOrDefault(i => i.DishId == dish.Id);
        if (existing is null)
        {
            var item = new CartItem { UserId = _currentUser.Id, DishId = dish.Id, Quantity = request.Quantity, Dish = dish };
            _cart.Add(item);
            items.Add(item);
        }
        else
        {
            existing.Quantity = Math.Min(MaxQuantityPerDish, existing.Quantity + request.Quantity);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ToDto(items);
    }

    public async Task<CartDto> UpdateItemAsync(Guid itemId, UpdateCartItemRequest request, CancellationToken cancellationToken = default)
    {
        var items = await LoadItemsAsync(cancellationToken);
        var item = items.FirstOrDefault(i => i.Id == itemId) ?? throw new NotFoundException("Cart item not found.");

        item.Quantity = request.Quantity;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ToDto(items);
    }

    public async Task<CartDto> RemoveItemAsync(Guid itemId, CancellationToken cancellationToken = default)
    {
        var items = await LoadItemsAsync(cancellationToken);
        var item = items.FirstOrDefault(i => i.Id == itemId) ?? throw new NotFoundException("Cart item not found.");

        _cart.Remove(item);
        items.Remove(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ToDto(items);
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        var items = await LoadItemsAsync(cancellationToken);
        _cart.RemoveRange(items);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<RepeatToCartResult> RepeatOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var items = await LoadItemsAsync(cancellationToken);

        var order = await _orders.GetWithItemsAsync(orderId, cancellationToken);
        if (order is null || order.CustomerId != _currentUser.Id)
        {
            throw new NotFoundException("Order not found.");
        }

        var dishes = (await _dishes.GetByIdsAsync(order.Items.Select(i => i.DishId), cancellationToken))
            .ToDictionary(d => d.Id);

        _cart.RemoveRange(items);
        items.Clear();

        var skipped = new List<string>();
        foreach (var orderItem in order.Items)
        {
            if (!dishes.TryGetValue(orderItem.DishId, out var dish) || !dish.IsAvailable)
            {
                skipped.Add(orderItem.DishName);
                continue;
            }

            var item = new CartItem { UserId = _currentUser.Id, DishId = dish.Id, Quantity = orderItem.Quantity, Dish = dish };
            _cart.Add(item);
            items.Add(item);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (items.Count > 0)
        {
            items = await _cart.GetItemsAsync(_currentUser.Id, cancellationToken);
        }

        return new RepeatToCartResult(ToDto(items), skipped);
    }

    private async Task<List<CartItem>> LoadItemsAsync(CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException("Authentication is required.");
        }

        return await _cart.GetItemsAsync(_currentUser.Id, cancellationToken);
    }

    private static CartDto ToDto(IReadOnlyCollection<CartItem> items)
    {
        if (items.Count == 0)
        {
            return CartDto.Empty;
        }

        var restaurant = items.First().Dish!.Restaurant!;
        var lines = items
            .OrderBy(i => i.Dish!.Name)
            .Select(i => new CartItemDto(
                i.Id,
                i.DishId,
                i.Dish!.Name,
                i.Dish.Price,
                i.Quantity,
                i.Dish.Price * i.Quantity,
                i.Dish.IsAvailable))
            .ToList();

        var subtotal = lines.Where(l => l.IsAvailable).Sum(l => l.Total);

        return new CartDto(
            restaurant.Id,
            restaurant.Name,
            restaurant.MinOrderAmount,
            lines,
            subtotal,
            lines.Sum(l => l.Quantity),
            subtotal >= restaurant.MinOrderAmount);
    }
}
