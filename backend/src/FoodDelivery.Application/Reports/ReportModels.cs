namespace FoodDelivery.Application.Reports;

public sealed record ReportPeriod(DateOnly From, DateOnly To)
{
    public int Days => To.DayNumber - From.DayNumber + 1;
}

public sealed record ReportColumn(string Key, string Title, string Type);

public sealed record ReportMetric(string Title, decimal Value, string Type);

public sealed record ReportChart(string Title, string LabelKey, string ValueKey, string ValueType);

public sealed record ReportDescriptor(string Code, string Title, string Description);

public sealed record ReportDto(
    string Code,
    string Title,
    string Description,
    DateOnly From,
    DateOnly To,
    DateTime GeneratedAt,
    IReadOnlyList<ReportColumn> Columns,
    IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows,
    IReadOnlyList<ReportMetric> Summary,
    ReportChart? Chart);

public sealed record OrderItemFact(Guid DishId, string DishName, int Quantity, decimal Total);

public sealed record OrderFact(
    Guid Id,
    Guid RestaurantId,
    string RestaurantName,
    string Status,
    string DeliveryType,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal Discount,
    decimal BonusUsed,
    decimal Total,
    DateTime CreatedAtUtc,
    IReadOnlyList<OrderItemFact> Items);

public sealed record RestaurantFact(Guid Id, string Name, string Cuisine, bool IsActive, decimal Rating, int ReviewsCount, int ReviewsInPeriod);

public sealed record ReportFacts(IReadOnlyList<OrderFact> Orders, IReadOnlyList<RestaurantFact> Restaurants);

public interface IReportDataSource
{
    Task<IReadOnlyList<OrderFact>> GetOrdersAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RestaurantFact>> GetRestaurantsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
}
