using FoodDelivery.Application.Common.Abstractions;

namespace FoodDelivery.Application.Reports.Templates;

public sealed record SalesRow(DateOnly Date, int Orders, int Delivered, int Cancelled, decimal Revenue, decimal AverageCheck, decimal DeliveryFees, decimal Discounts);

public sealed class SalesReport : ReportTemplate<SalesRow>
{
    public SalesReport(IReportDataSource dataSource, IRestaurantClock clock) : base(dataSource, clock)
    {
    }

    public override ReportDescriptor Descriptor { get; } = new(
        "sales",
        "Продажі за днями",
        "Кількість замовлень, виторг і середній чек за кожен день періоду. Виторг рахується лише з виконаних замовлень.");

    protected override IReadOnlyList<ReportColumn> Columns { get; } = new[]
    {
        new ReportColumn("date", "Дата", "date"),
        new ReportColumn("orders", "Замовлень", "number"),
        new ReportColumn("delivered", "Виконано", "number"),
        new ReportColumn("cancelled", "Скасовано", "number"),
        new ReportColumn("revenue", "Виторг", "money"),
        new ReportColumn("averageCheck", "Середній чек", "money"),
        new ReportColumn("deliveryFees", "Доставка", "money"),
        new ReportColumn("discounts", "Знижки й бонуси", "money")
    };

    protected override ReportChart? Chart { get; } = new("Виторг за днями", "date", "revenue", "money");

    protected override IEnumerable<SalesRow> Aggregate(ReportFacts facts, ReportPeriod period)
    {
        var byDay = facts.Orders.ToLookup(o => DateOnly.FromDateTime(Clock.ToLocal(o.CreatedAtUtc)));

        for (var day = period.From; day <= period.To; day = day.AddDays(1))
        {
            var orders = byDay[day].ToList();
            var delivered = orders.Where(o => o.Status == "Delivered").ToList();
            var revenue = delivered.Sum(o => o.Total);

            yield return new SalesRow(
                day,
                orders.Count,
                delivered.Count,
                orders.Count(o => o.Status == "Cancelled"),
                revenue,
                Average(revenue, delivered.Count),
                delivered.Sum(o => o.DeliveryFee),
                delivered.Sum(o => o.Discount + o.BonusUsed));
        }
    }

    protected override IReadOnlyDictionary<string, object?> ToCells(SalesRow row) => new Dictionary<string, object?>
    {
        ["date"] = row.Date,
        ["orders"] = row.Orders,
        ["delivered"] = row.Delivered,
        ["cancelled"] = row.Cancelled,
        ["revenue"] = row.Revenue,
        ["averageCheck"] = row.AverageCheck,
        ["deliveryFees"] = row.DeliveryFees,
        ["discounts"] = row.Discounts
    };

    protected override IReadOnlyList<ReportMetric> Summarize(IReadOnlyList<SalesRow> rows, ReportFacts facts)
    {
        var orders = rows.Sum(r => r.Orders);
        var delivered = rows.Sum(r => r.Delivered);
        var revenue = rows.Sum(r => r.Revenue);

        return new[]
        {
            new ReportMetric("Виторг", revenue, "money"),
            new ReportMetric("Замовлень", orders, "number"),
            new ReportMetric("Середній чек", Average(revenue, delivered), "money"),
            new ReportMetric("Скасовано", Percent(rows.Sum(r => r.Cancelled), orders), "percent")
        };
    }
}
