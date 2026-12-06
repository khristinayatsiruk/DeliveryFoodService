namespace FoodDelivery.Application.Orders;

public interface ICheckoutFacade
{
    Task<CheckoutQuoteDto> QuoteAsync(CheckoutRequest request, CancellationToken cancellationToken = default);
    Task<OrderDetailsDto> PlaceOrderAsync(CheckoutRequest request, CancellationToken cancellationToken = default);
    Task<OrderDetailsDto> ReorderAsync(Guid orderId, ReorderRequest request, CancellationToken cancellationToken = default);
}
