using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;

namespace FoodDelivery.Application.Reports.Templates;

public interface IReport
{
    ReportDescriptor Descriptor { get; }
    Task<ReportDto> GenerateAsync(ReportPeriod period, CancellationToken cancellationToken = default);
}

public abstract class ReportTemplate<TRow> : IReport
{
    public const int MaxPeriodDays = 366;

    protected ReportTemplate(IReportDataSource dataSource, IRestaurantClock clock)
    {
        DataSource = dataSource;
        Clock = clock;
    }

    protected IReportDataSource DataSource { get; }
    protected IRestaurantClock Clock { get; }

    public abstract ReportDescriptor Descriptor { get; }
    protected abstract IReadOnlyList<ReportColumn> Columns { get; }

    public async Task<ReportDto> GenerateAsync(ReportPeriod period, CancellationToken cancellationToken = default)
    {
        Validate(period);

        var fromUtc = Clock.StartOfDayUtc(period.From);
        var toUtc = Clock.StartOfDayUtc(period.To.AddDays(1));
        var facts = await LoadAsync(fromUtc, toUtc, cancellationToken);

        var rows = Order(Aggregate(facts, period)).ToList();
        var visible = Limit(rows).ToList();

        return new ReportDto(
            Descriptor.Code,
            Descriptor.Title,
            Descriptor.Description,
            period.From,
            period.To,
            DateTime.UtcNow,
            Columns,
            visible.Select(ToCells).ToList(),
            Summarize(rows, facts),
            Chart);
    }

    protected virtual void Validate(ReportPeriod period)
    {
        if (period.To < period.From)
        {
            throw new BadRequestException("The end of the period must not be earlier than its start.");
        }

        if (period.Days > MaxPeriodDays)
        {
            throw new BadRequestException($"The period must not exceed {MaxPeriodDays} days.");
        }
    }

    protected virtual async Task<ReportFacts> LoadAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken) =>
        new(await DataSource.GetOrdersAsync(fromUtc, toUtc, cancellationToken), Array.Empty<RestaurantFact>());

    protected abstract IEnumerable<TRow> Aggregate(ReportFacts facts, ReportPeriod period);

    protected virtual IEnumerable<TRow> Order(IEnumerable<TRow> rows) => rows;

    protected virtual IEnumerable<TRow> Limit(IReadOnlyList<TRow> rows) => rows;

    protected abstract IReadOnlyDictionary<string, object?> ToCells(TRow row);

    protected virtual IReadOnlyList<ReportMetric> Summarize(IReadOnlyList<TRow> rows, ReportFacts facts) => Array.Empty<ReportMetric>();

    protected virtual ReportChart? Chart => null;

    protected static decimal Percent(int part, int total) => total == 0 ? 0 : Math.Round(part * 100m / total, 1);

    protected static decimal Average(decimal sum, int count) => count == 0 ? 0 : Math.Round(sum / count, 2);
}
