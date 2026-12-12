using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Delivery.Tracking;
using FoodDelivery.Application.Reports;

namespace FoodDelivery.Application.Admin;

public interface IAdminDashboardService
{
    Task<AdminDashboardDto> GetAsync(CancellationToken cancellationToken = default);
}

public sealed class AdminDashboardService : IAdminDashboardService
{
    private readonly IAdminQueries _queries;
    private readonly IReportService _reports;
    private readonly IRestaurantClock _clock;
    private readonly IActiveDeliveryRegistry _deliveries;

    public AdminDashboardService(IAdminQueries queries, IReportService reports, IRestaurantClock clock, IActiveDeliveryRegistry deliveries)
    {
        _queries = queries;
        _reports = reports;
        _clock = clock;
        _deliveries = deliveries;
    }

    public async Task<AdminDashboardDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var today = _clock.LocalToday();
        var counters = await _queries.GetCountersAsync(_clock.StartOfDayUtc(today), cancellationToken);
        var sales = await _reports.GenerateAsync("sales", today.AddDays(-6), today, cancellationToken);

        var week = sales.Rows
            .Select(r => new DailyRevenuePoint((DateOnly)r["date"]!, (int)r["orders"]!, (decimal)r["revenue"]!))
            .ToList();

        return new AdminDashboardDto(counters, week, _deliveries.All().Count);
    }
}
