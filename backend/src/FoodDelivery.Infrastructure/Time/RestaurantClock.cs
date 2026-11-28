using FoodDelivery.Application.Common.Abstractions;
using Microsoft.Extensions.Options;

namespace FoodDelivery.Infrastructure.Time;

public sealed class RestaurantClock : IRestaurantClock
{
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;

    public RestaurantClock(TimeProvider timeProvider, IOptions<CatalogOptions> options)
    {
        _timeProvider = timeProvider;
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZoneId);
    }

    public TimeOnly LocalTimeNow() =>
        TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), _timeZone).DateTime);
}
