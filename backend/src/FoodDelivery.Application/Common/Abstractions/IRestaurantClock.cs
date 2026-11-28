namespace FoodDelivery.Application.Common.Abstractions;

public interface IRestaurantClock
{
    TimeOnly LocalTimeNow();
}
