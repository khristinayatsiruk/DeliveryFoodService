namespace FoodDelivery.Application.Cart;

public interface ICartService
{
    Task<CartDto> GetAsync(CancellationToken cancellationToken = default);
    Task<CartDto> AddItemAsync(AddCartItemRequest request, CancellationToken cancellationToken = default);
    Task<CartDto> UpdateItemAsync(Guid itemId, UpdateCartItemRequest request, CancellationToken cancellationToken = default);
    Task<CartDto> RemoveItemAsync(Guid itemId, CancellationToken cancellationToken = default);
    Task ClearAsync(CancellationToken cancellationToken = default);
    Task<RepeatToCartResult> RepeatOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
}
