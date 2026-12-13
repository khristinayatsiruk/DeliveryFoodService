using FoodDelivery.Application.Delivery;
using FoodDelivery.Domain.Enums;
using FoodDelivery.Tests.Support;

namespace FoodDelivery.Tests.Patterns;

public class DeliveryStrategyTests
{
    private readonly DeliveryStrategyFactory _factory = new(new FakeTariffProvider());

    [Theory]
    [InlineData(DeliveryType.Standard, typeof(StandardDeliveryStrategy))]
    [InlineData(DeliveryType.Express, typeof(ExpressDeliveryStrategy))]
    [InlineData(DeliveryType.Pickup, typeof(PickupStrategy))]
    public void Factory_CreatesStrategyForEachType(DeliveryType type, Type expected)
    {
        var strategy = _factory.Create(type);

        Assert.IsType(expected, strategy);
        Assert.Equal(type, strategy.Type);
    }

    [Fact]
    public void Factory_RejectsUnknownType()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _factory.Create((DeliveryType)99));
    }

    [Fact]
    public void Standard_ChargesBasePlusRoundedUpKilometres()
    {
        var context = new DeliveryContext(TestData.Restaurant(avgDeliveryMinutes: 40), TestData.NearbyAddress);

        var quote = _factory.Create(DeliveryType.Standard).Quote(context);

        Assert.InRange(context.DistanceKm, 0.5, 1);
        Assert.Equal(47, quote.Fee);
        Assert.Equal(TimeSpan.FromMinutes(40), quote.EstimatedTime);
    }

    [Fact]
    public void Express_IsMoreExpensiveButFaster()
    {
        var context = new DeliveryContext(TestData.Restaurant(avgDeliveryMinutes: 40), TestData.NearbyAddress);

        var standard = _factory.Create(DeliveryType.Standard).Quote(context);
        var express = _factory.Create(DeliveryType.Express).Quote(context);

        Assert.Equal(91, express.Fee);
        Assert.True(express.Fee > standard.Fee);
        Assert.True(express.EstimatedTime < standard.EstimatedTime);
    }

    [Fact]
    public void Express_NeverPromisesLessThanMinimum()
    {
        var context = new DeliveryContext(TestData.Restaurant(avgDeliveryMinutes: 25), TestData.NearbyAddress);

        Assert.Equal(TimeSpan.FromMinutes(20), _factory.Create(DeliveryType.Express).EstimateTime(context));
    }

    [Fact]
    public void Pickup_IsFreeAndTakesHalfOfDeliveryTime()
    {
        var context = new DeliveryContext(TestData.Restaurant(avgDeliveryMinutes: 50), null);

        var quote = _factory.Create(DeliveryType.Pickup).Quote(context);

        Assert.Equal(0, quote.Fee);
        Assert.Equal(TimeSpan.FromMinutes(25), quote.EstimatedTime);
    }
}
