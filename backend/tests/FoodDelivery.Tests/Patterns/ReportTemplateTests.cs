using FoodDelivery.Application.Common.Exceptions;
using FoodDelivery.Application.Reports;
using FoodDelivery.Application.Reports.Templates;
using FoodDelivery.Tests.Support;

namespace FoodDelivery.Tests.Patterns;

public class ReportTemplateTests
{
    private static readonly Guid Burgers = Guid.NewGuid();
    private static readonly Guid Pizza = Guid.NewGuid();
    private static readonly Guid Cheeseburger = Guid.NewGuid();
    private static readonly Guid Fries = Guid.NewGuid();
    private static readonly Guid Margherita = Guid.NewGuid();

    private readonly InMemoryReportData _data = new();
    private readonly UtcClock _clock = new(new DateTime(2026, 12, 10, 15, 0, 0, DateTimeKind.Utc));

    public ReportTemplateTests()
    {
        AddOrder(Burgers, "Burger Yard", "Delivered", 300, 1, 12, (Cheeseburger, "Чізбургер", 2, 260), (Fries, "Картопля", 1, 40));
        AddOrder(Burgers, "Burger Yard", "Delivered", 200, 1, 18, (Cheeseburger, "Чізбургер", 1, 130), (Fries, "Картопля", 2, 70));
        AddOrder(Burgers, "Burger Yard", "Cancelled", 150, 2, 10, (Fries, "Картопля", 3, 150));
        AddOrder(Pizza, "Trattoria", "Delivered", 500, 3, 20, (Margherita, "Маргарита", 2, 500));
        AddOrder(Pizza, "Trattoria", "Preparing", 250, 3, 21, (Margherita, "Маргарита", 1, 250));
        AddOrder(Pizza, "Trattoria", "Delivered", 999, 20, 12, (Margherita, "Маргарита", 4, 999));

        _data.Restaurants.Add(new RestaurantFact(Burgers, "Burger Yard", "American", true, 4.2m, 10, 2));
        _data.Restaurants.Add(new RestaurantFact(Pizza, "Trattoria", "Italian", true, 4.8m, 5, 1));
        _data.Restaurants.Add(new RestaurantFact(Guid.NewGuid(), "Closed Place", "Georgian", false, 0, 0, 0));
    }

    private void AddOrder(Guid restaurantId, string restaurant, string status, decimal total, int day, int hour, params (Guid Id, string Name, int Qty, decimal Total)[] items) =>
        _data.Orders.Add(new OrderFact(
            Guid.NewGuid(), restaurantId, restaurant, status, "Standard",
            total, 0, 0, 0, total,
            new DateTime(2026, 12, day, hour, 0, 0, DateTimeKind.Utc),
            items.Select(i => new OrderItemFact(i.Id, i.Name, i.Qty, i.Total)).ToList()));

    private static ReportPeriod Period => new(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 7));

    [Fact]
    public async Task SalesReport_ProducesRowForEveryDayOfPeriod()
    {
        var report = await new SalesReport(_data, _clock).GenerateAsync(Period);

        Assert.Equal(7, report.Rows.Count);
        var first = report.Rows[0];
        Assert.Equal(new DateOnly(2026, 12, 1), first["date"]);
        Assert.Equal(2, first["orders"]);
        Assert.Equal(500m, first["revenue"]);
        Assert.Equal(250m, first["averageCheck"]);
        Assert.Equal(0, report.Rows[3]["orders"]);
    }

    [Fact]
    public async Task SalesReport_SummaryCountsOnlyDeliveredRevenue()
    {
        var report = await new SalesReport(_data, _clock).GenerateAsync(Period);

        var summary = report.Summary.ToDictionary(m => m.Title, m => m.Value);
        Assert.Equal(1000, summary["Виторг"]);
        Assert.Equal(5, summary["Замовлень"]);
        Assert.Equal(333.33m, summary["Середній чек"]);
        Assert.Equal(20, summary["Скасовано"]);
        Assert.Equal("revenue", report.Chart!.ValueKey);
    }

    [Fact]
    public async Task Template_LoadsDataForWholeLastDay()
    {
        await new SalesReport(_data, _clock).GenerateAsync(Period);

        Assert.Equal(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), _data.LastOrderQuery!.Value.From);
        Assert.Equal(new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc), _data.LastOrderQuery!.Value.To);
    }

    [Fact]
    public async Task PopularDishes_AreSortedByPortionsFromDeliveredOrders()
    {
        var report = await new PopularDishesReport(_data, _clock).GenerateAsync(Period);

        Assert.Equal(new object?[] { "Чізбургер", "Картопля", "Маргарита" }, report.Rows.Select(r => r["dish"]));
        Assert.Equal(3, report.Rows[0]["quantity"]);
        Assert.Equal(390m, report.Rows[0]["revenue"]);
        Assert.Equal(37.5m, report.Rows[0]["share"]);
        Assert.Equal(2, report.Rows[1]["orders"]);
    }

    [Fact]
    public async Task RestaurantRating_CombinesReviewsAndOrders()
    {
        var report = await new RestaurantRatingReport(_data, _clock).GenerateAsync(Period);

        Assert.Equal(new object?[] { "Trattoria", "Burger Yard", "Closed Place (неактивний)" }, report.Rows.Select(r => r["restaurant"]));
        var burgers = report.Rows[1];
        Assert.Equal(2, burgers["delivered"]);
        Assert.Equal(500m, burgers["revenue"]);
        Assert.Equal(33.3m, burgers["cancelRate"]);
        var summary = report.Summary.ToDictionary(m => m.Title, m => m.Value);
        Assert.Equal(4.5m, summary["Середній рейтинг"]);
        Assert.Equal(2, summary["Активних закладів"]);
    }

    [Fact]
    public async Task Template_RejectsReversedPeriod()
    {
        var reversed = new ReportPeriod(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 1));

        await Assert.ThrowsAsync<BadRequestException>(() => new SalesReport(_data, _clock).GenerateAsync(reversed));
    }

    [Fact]
    public async Task Template_RejectsTooLongPeriod()
    {
        var tooLong = new ReportPeriod(new DateOnly(2025, 1, 1), new DateOnly(2026, 12, 1));

        await Assert.ThrowsAsync<BadRequestException>(() => new PopularDishesReport(_data, _clock).GenerateAsync(tooLong));
    }

    [Fact]
    public async Task ReportService_UsesLastThirtyDaysByDefaultAndExportsCsv()
    {
        var service = new ReportService(new IReport[] { new SalesReport(_data, _clock), new PopularDishesReport(_data, _clock) }, _clock);

        var report = await service.GenerateAsync("SALES", null, null);
        var csv = await service.ExportCsvAsync("popular-dishes", Period.From, Period.To);
        var text = System.Text.Encoding.UTF8.GetString(csv.Content).TrimStart('﻿');

        Assert.Equal(new DateOnly(2026, 11, 11), report.From);
        Assert.Equal(new DateOnly(2026, 12, 10), report.To);
        Assert.Equal(30, report.Rows.Count);
        Assert.Equal("popular-dishes_2026-12-01_2026-12-07.csv", csv.FileName);
        Assert.StartsWith("Страва;Заклад;Порцій;Замовлень;Виторг;Частка порцій", text);
        Assert.Contains("Чізбургер;Burger Yard;3;2;390;37.5", text);
        await Assert.ThrowsAsync<NotFoundException>(() => service.GenerateAsync("unknown", null, null));
    }
}
