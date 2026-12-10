namespace FoodDelivery.Infrastructure.Persistence.Seed;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public string AdminEmail { get; init; } = string.Empty;
    public string AdminPassword { get; init; } = string.Empty;
    public string AdminFullName { get; init; } = "Administrator";
    public bool DemoCatalog { get; init; } = true;
    public string CourierPassword { get; init; } = string.Empty;
}
