namespace FoodDelivery.Application.Common.Abstractions;

public interface IRestaurantClock
{
    TimeOnly LocalTimeNow();
    DateOnly LocalToday();
    DateTime ToLocal(DateTime utc);
    DateTime StartOfDayUtc(DateOnly localDate);
}
