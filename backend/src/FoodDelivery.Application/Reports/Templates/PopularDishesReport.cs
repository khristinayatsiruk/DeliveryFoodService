using FoodDelivery.Application.Common.Abstractions;

namespace FoodDelivery.Application.Reports.Templates;

public sealed record PopularDishRow(Guid DishId, string Dish, string Restaurant, int Quantity, int Orders, decimal Revenue, decimal Share);

public sealed class PopularDishesReport : ReportTemplate<PopularDishRow>
{
    private const int TopCount = 50;

    public PopularDishesReport(IReportDataSource dataSource, IRestaurantClock clock) : base(dataSource, clock)
    {
    }

    public override ReportDescriptor Descriptor { get; } = new(
        "popular-dishes",
        "Популярні страви",
        "Найчастіше замовлювані страви за кількістю порцій у виконаних замовленнях (топ-50).");

    protected override IReadOnlyList<ReportColumn> Columns { get; } = new[]
    {
        new ReportColumn("dish", "Страва", "text"),
        new ReportColumn("restaurant", "Заклад", "text"),
        new ReportColumn("quantity", "Порцій", "number"),
        new ReportColumn("orders", "Замовлень", "number"),
        new ReportColumn("revenue", "Виторг", "money"),
        new ReportColumn("share", "Частка порцій", "percent")
    };

    protected override ReportChart? Chart { get; } = new("Топ страв за порціями", "dish", "quantity", "number");

    protected override IEnumerable<PopularDishRow> Aggregate(ReportFacts facts, ReportPeriod period)
    {
        var lines = facts.Orders
            .Where(o => o.Status == "Delivered")
            .SelectMany(o => o.Items.Select(i => (Order: o, Item: i)))
            .ToList();
        var totalQuantity = lines.Sum(l => l.Item.Quantity);

        return lines
            .GroupBy(l => l.Item.DishId)
            .Select(g =>
            {
                var quantity = g.Sum(l => l.Item.Quantity);
                var latest = g.OrderByDescending(l => l.Order.CreatedAtUtc).First();
                return new PopularDishRow(
                    g.Key,
                    latest.Item.DishName,
                    latest.Order.RestaurantName,
                    quantity,
                    g.Select(l => l.Order.Id).Distinct().Count(),
                    g.Sum(l => l.Item.Total),
                    Percent(quantity, totalQuantity));
            });
    }

    protected override IEnumerable<PopularDishRow> Order(IEnumerable<PopularDishRow> rows) =>
        rows.OrderByDescending(r => r.Quantity).ThenByDescending(r => r.Revenue).ThenBy(r => r.Dish);

    protected override IEnumerable<PopularDishRow> Limit(IReadOnlyList<PopularDishRow> rows) => rows.Take(TopCount);

    protected override IReadOnlyDictionary<string, object?> ToCells(PopularDishRow row) => new Dictionary<string, object?>
    {
        ["dish"] = row.Dish,
        ["restaurant"] = row.Restaurant,
        ["quantity"] = row.Quantity,
        ["orders"] = row.Orders,
        ["revenue"] = row.Revenue,
        ["share"] = row.Share
    };

    protected override IReadOnlyList<ReportMetric> Summarize(IReadOnlyList<PopularDishRow> rows, ReportFacts facts) => new[]
    {
        new ReportMetric("Продано порцій", rows.Sum(r => r.Quantity), "number"),
        new ReportMetric("Різних страв", rows.Count, "number"),
        new ReportMetric("Виторг зі страв", rows.Sum(r => r.Revenue), "money")
    };
}
