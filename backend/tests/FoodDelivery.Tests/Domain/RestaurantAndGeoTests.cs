using FoodDelivery.Domain.Entities;
using FoodDelivery.Tests.Support;

namespace FoodDelivery.Tests.Domain;

public class RestaurantAndGeoTests
{
    [Theory]
    [InlineData("09:59", false)]
    [InlineData("10:00", true)]
    [InlineData("21:59", true)]
    [InlineData("22:00", false)]
    public void IsOpenAt_RespectsDaytimeHours(string time, bool expected)
    {
        var restaurant = TestData.Restaurant();

        Assert.Equal(expected, restaurant.IsOpenAt(TimeOnly.Parse(time)));
    }

    [Theory]
    [InlineData("23:30", true)]
    [InlineData("01:30", true)]
    [InlineData("02:00", false)]
    [InlineData("12:00", false)]
    public void IsOpenAt_SupportsHoursPastMidnight(string time, bool expected)
    {
        var restaurant = TestData.Restaurant();
        restaurant.OpensAt = new TimeOnly(18, 0);
        restaurant.ClosesAt = new TimeOnly(2, 0);

        Assert.Equal(expected, restaurant.IsOpenAt(TimeOnly.Parse(time)));
    }

    [Fact]
    public void IsOpenAt_IsFalseForInactiveRestaurant()
    {
        var restaurant = TestData.Restaurant();
        restaurant.IsActive = false;

        Assert.False(restaurant.IsOpenAt(new TimeOnly(12, 0)));
    }

    [Fact]
    public void AddReview_RecalculatesRating()
    {
        var restaurant = TestData.Restaurant();

        restaurant.AddReview(new Review { Rating = 5, OrderId = Guid.NewGuid() });
        restaurant.AddReview(new Review { Rating = 4, OrderId = Guid.NewGuid() });

        Assert.Equal(4.5m, restaurant.Rating);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void AddReview_RejectsInvalidRating(int rating)
    {
        var restaurant = TestData.Restaurant();

        Assert.Throws<ArgumentOutOfRangeException>(() => restaurant.AddReview(new Review { Rating = rating }));
    }

    [Fact]
    public void DistanceKmTo_MatchesKnownDistance()
    {
        var distance = TestData.RynokSquare.DistanceKmTo(TestData.Kyiv);

        Assert.InRange(distance, 465, 475);
        Assert.Equal(0, TestData.RynokSquare.DistanceKmTo(TestData.RynokSquare), 6);
    }
}
