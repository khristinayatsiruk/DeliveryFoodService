namespace FoodDelivery.Infrastructure.Time;

public sealed class CatalogOptions
{
    public const string SectionName = "Catalog";

    public string TimeZoneId { get; init; } = "Europe/Kyiv";
}
