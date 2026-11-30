namespace FoodDelivery.Application.Orders.Validation;

public interface IOrderValidator
{
    OrderValidationResult Validate(OrderValidationContext context);
}

public sealed class OrderValidator : IOrderValidator
{
    private readonly OrderValidationHandler _chain;

    public OrderValidator()
    {
        _chain = new RestaurantOpenHandler();
        _chain
            .SetNext(new DishAvailabilityHandler())
            .SetNext(new MinOrderAmountHandler())
            .SetNext(new DeliveryAddressHandler());
    }

    public OrderValidationResult Validate(OrderValidationContext context) => _chain.Handle(context);
}
