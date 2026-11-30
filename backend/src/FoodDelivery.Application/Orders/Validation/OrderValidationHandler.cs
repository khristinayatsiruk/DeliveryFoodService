namespace FoodDelivery.Application.Orders.Validation;

public abstract class OrderValidationHandler
{
    private OrderValidationHandler? _next;

    public OrderValidationHandler SetNext(OrderValidationHandler next)
    {
        _next = next;
        return next;
    }

    public OrderValidationResult Handle(OrderValidationContext context)
    {
        var result = Check(context);
        if (!result.IsValid || _next is null)
        {
            return result;
        }

        return _next.Handle(context);
    }

    protected abstract OrderValidationResult Check(OrderValidationContext context);
}
