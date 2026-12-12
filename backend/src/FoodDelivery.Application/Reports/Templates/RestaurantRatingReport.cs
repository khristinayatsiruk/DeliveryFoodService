using FoodDelivery.Application.Common.Abstractions;

namespace FoodDelivery.Application.Reports.Templates;

public sealed record RestaurantRatingRow(
    Guid RestaurantId,
    string Restaurant,
    string Cuisine,
    bool IsActive,
    decimal Rating,
    int Reviews,
    int NewReviews,
    int Delivered,
    decimal Revenue,
    decimal AverageCheck,
    decimal CancelRate);

public sealed class RestaurantRatingReport : ReportTemplate<RestaurantRatingRow>
{
    public RestaurantRatingReport(IReportDataSource dataSource, IRestaurantClock clock) : base(dataSource, clock)
    {
    }

    public override ReportDescriptor Descriptor { get; } = new(
        "restaurant-rating",
        "Рейтинг закладів",
        "Оцінки, відгуки, виторг і частка скасувань по кожному закладу за період.");

    protected override IReadOnlyList<ReportColumn> Columns { get; } = new[]
    {
        new ReportColumn("restaurant", "Заклад", "text"),
        new ReportColumn("cuisine", "Кухня", "text"),
        new ReportColumn("rating", "Рейтинг", "rating"),
        new ReportColumn("reviews", "Відгуків", "number"),
        new ReportColumn("newReviews", "Нових відгуків", "number"),
        new ReportColumn("delivered", "Виконано", "number"),
        new ReportColumn("revenue", "Виторг", "money"),
        new ReportColumn("averageCheck", "Середній чек", "money"),
        new ReportColumn("cancelRate", "Скасування", "percent")
    };

    protected override ReportChart? Chart { get; } = new("Виторг закладів", "restaurant", "revenue", "money");

    protected override async Task<ReportFacts> LoadAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        var orders = await DataSource.GetOrdersAsync(fromUtc, toUtc, cancellationToken);
        var restaurants = await DataSource.GetRestaurantsAsync(fromUtc, toUtc, cancellationToken);
        return new ReportFacts(orders, restaurants);
    }

    protected override IEnumerable<RestaurantRatingRow> Aggregate(ReportFacts facts, ReportPeriod period)
    {
        var ordersByRestaurant = facts.Orders.ToLookup(o => o.RestaurantId);

        foreach (var restaurant in facts.Restaurants)
        {
            var orders = ordersByRestaurant[restaurant.Id].ToList();
            var delivered = orders.Where(o => o.Status == "Delivered").ToList();
            var revenue = delivered.Sum(o => o.Total);

            yield return new RestaurantRatingRow(
                restaurant.Id,
                restaurant.Name,
                restaurant.Cuisine,
                restaurant.IsActive,
                restaurant.Rating,
                restaurant.ReviewsCount,
                restaurant.ReviewsInPeriod,
                delivered.Count,
                revenue,
                Average(revenue, delivered.Count),
                Percent(orders.Count(o => o.Status == "Cancelled"), orders.Count));
        }
    }

    protected override IEnumerable<RestaurantRatingRow> Order(IEnumerable<RestaurantRatingRow> rows) =>
        rows.OrderByDescending(r => r.Rating).ThenByDescending(r => r.Revenue).ThenBy(r => r.Restaurant);

    protected override IReadOnlyDictionary<string, object?> ToCells(RestaurantRatingRow row) => new Dictionary<string, object?>
    {
        ["restaurant"] = row.IsActive ? row.Restaurant : $"{row.Restaurant} (неактивний)",
        ["cuisine"] = row.Cuisine,
        ["rating"] = row.Rating,
        ["reviews"] = row.Reviews,
        ["newReviews"] = row.NewReviews,
        ["delivered"] = row.Delivered,
        ["revenue"] = row.Revenue,
        ["averageCheck"] = row.AverageCheck,
        ["cancelRate"] = row.CancelRate
    };

    protected override IReadOnlyList<ReportMetric> Summarize(IReadOnlyList<RestaurantRatingRow> rows, ReportFacts facts)
    {
        var rated = rows.Where(r => r.Reviews > 0).ToList();
        return new[]
        {
            new ReportMetric("Середній рейтинг", rated.Count == 0 ? 0 : Math.Round(rated.Average(r => r.Rating), 2), "rating"),
            new ReportMetric("Нових відгуків", rows.Sum(r => r.NewReviews), "number"),
            new ReportMetric("Активних закладів", rows.Count(r => r.IsActive), "number"),
            new ReportMetric("Виторг", rows.Sum(r => r.Revenue), "money")
        };
    }
}
