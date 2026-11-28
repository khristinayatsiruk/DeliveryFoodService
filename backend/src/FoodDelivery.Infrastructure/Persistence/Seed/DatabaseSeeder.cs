using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Domain.Entities;
using FoodDelivery.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FoodDelivery.Infrastructure.Persistence.Seed;

public sealed class DatabaseSeeder
{
    private readonly FoodDeliveryDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly SeedOptions _options;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        FoodDeliveryDbContext context,
        IPasswordHasher passwordHasher,
        IOptions<SeedOptions> options,
        ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _options = options.Value;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedAdminAsync(cancellationToken);
        await SeedDeliveryTariffsAsync(cancellationToken);
        await SeedCatalogAsync(cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedAdminAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.AdminEmail) || string.IsNullOrWhiteSpace(_options.AdminPassword))
        {
            return;
        }

        if (await _context.Users.AnyAsync(u => u.Role == UserRole.Admin, cancellationToken))
        {
            return;
        }

        _context.Users.Add(new User
        {
            Email = User.NormalizeEmail(_options.AdminEmail),
            PasswordHash = _passwordHasher.Hash(_options.AdminPassword),
            FullName = _options.AdminFullName,
            Role = UserRole.Admin
        });

        _logger.LogInformation("Seeded administrator account {Email}", _options.AdminEmail);
    }

    private async Task SeedCatalogAsync(CancellationToken cancellationToken)
    {
        if (!_options.DemoCatalog || await _context.Restaurants.AnyAsync(cancellationToken))
        {
            return;
        }

        _context.Restaurants.AddRange(CatalogSeedData.Create());
        _logger.LogInformation("Seeded demo catalog");
    }

    private async Task SeedDeliveryTariffsAsync(CancellationToken cancellationToken)
    {
        if (await _context.DeliveryTariffs.AnyAsync(cancellationToken))
        {
            return;
        }

        _context.DeliveryTariffs.AddRange(
            new DeliveryTariff { DeliveryType = DeliveryType.Standard, BaseFee = 39m, PerKmFee = 8m, ExtraMinutes = 0 },
            new DeliveryTariff { DeliveryType = DeliveryType.Express, BaseFee = 79m, PerKmFee = 12m, ExtraMinutes = -15 },
            new DeliveryTariff { DeliveryType = DeliveryType.Pickup, BaseFee = 0m, PerKmFee = 0m, ExtraMinutes = 0 });
    }
}
