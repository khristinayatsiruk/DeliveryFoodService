using System.Globalization;
using System.Text;
using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Reports.Templates;

namespace FoodDelivery.Application.Reports;

public sealed record ReportFile(string FileName, byte[] Content);

public interface IReportService
{
    IReadOnlyList<ReportDescriptor> GetAvailable();
    Task<ReportDto> GenerateAsync(string code, DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default);
    Task<ReportFile> ExportCsvAsync(string code, DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default);
}

public sealed class ReportService : IReportService
{
    private const int DefaultPeriodDays = 30;

    private readonly IReadOnlyDictionary<string, IReport> _reports;
    private readonly IRestaurantClock _clock;

    public ReportService(IEnumerable<IReport> reports, IRestaurantClock clock)
    {
        _reports = reports.ToDictionary(r => r.Descriptor.Code, StringComparer.OrdinalIgnoreCase);
        _clock = clock;
    }

    public IReadOnlyList<ReportDescriptor> GetAvailable() => _reports.Values.Select(r => r.Descriptor).ToList();

    public Task<ReportDto> GenerateAsync(string code, DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default)
    {
        if (!_reports.TryGetValue(code, out var report))
        {
            throw new NotFoundException("Report not found.");
        }

        var end = to ?? _clock.LocalToday();
        var start = from ?? end.AddDays(-(DefaultPeriodDays - 1));
        return report.GenerateAsync(new ReportPeriod(start, end), cancellationToken);
    }

    public async Task<ReportFile> ExportCsvAsync(string code, DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default)
    {
        var report = await GenerateAsync(code, from, to, cancellationToken);
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(';', report.Columns.Select(c => Escape(c.Title))));

        foreach (var row in report.Rows)
        {
            csv.AppendLine(string.Join(';', report.Columns.Select(c => Escape(Format(row.GetValueOrDefault(c.Key))))));
        }

        csv.AppendLine();
        foreach (var metric in report.Summary)
        {
            csv.AppendLine($"{Escape(metric.Title)};{Format(metric.Value)}");
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        return new ReportFile($"{report.Code}_{report.From:yyyy-MM-dd}_{report.To:yyyy-MM-dd}.csv", bytes);
    }

    private static string Format(object? value) => value switch
    {
        null => string.Empty,
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        decimal number => number.ToString("0.##", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };

    private static string Escape(string value) =>
        value.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
}
