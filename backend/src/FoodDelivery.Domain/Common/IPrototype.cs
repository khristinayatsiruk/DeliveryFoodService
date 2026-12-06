namespace FoodDelivery.Domain.Common;

public interface IPrototype<out T>
{
    T Clone();
}
