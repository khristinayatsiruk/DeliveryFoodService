using FoodDelivery.Infrastructure.Persistence;
using FoodDelivery.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;

namespace FoodDelivery.Api.Extensions;

public static class MigrationExtensions
{
    public static async Task ApplyMigrationsAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FoodDeliveryDbContext>();
        await context.Database.MigrateAsync();

        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
    }
}
