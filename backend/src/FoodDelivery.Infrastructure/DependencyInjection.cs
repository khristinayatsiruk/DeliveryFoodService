using FoodDelivery.Application.Catalog;
using FoodDelivery.Application.Common.Abstractions;
using FoodDelivery.Application.Admin;
using FoodDelivery.Application.Delivery;
using FoodDelivery.Application.Delivery.Routing;
using FoodDelivery.Application.Delivery.Tracking;
using FoodDelivery.Infrastructure.Routing;
using FoodDelivery.Application.Loyalty;
using FoodDelivery.Application.Notifications;
using FoodDelivery.Application.Reports;
using FoodDelivery.Application.Payments;
using FoodDelivery.Application.Orders;
using FoodDelivery.Infrastructure.Delivery;
using FoodDelivery.Infrastructure.Payments;
using FoodDelivery.Infrastructure.Persistence;
using FoodDelivery.Infrastructure.Persistence.Queries;
using FoodDelivery.Infrastructure.Persistence.Repositories;
using FoodDelivery.Infrastructure.Persistence.Seed;
using FoodDelivery.Infrastructure.Security;
using FoodDelivery.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FoodDelivery.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("Connection string 'Database' is not configured.");

        services.AddDbContext<FoodDeliveryDbContext>(options =>
            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRestaurantRepository, RestaurantRepository>();
        services.AddScoped<IDishRepository, DishRepository>();
        services.AddScoped<IOrderReadRepository, OrderReadRepository>();
        services.AddScoped<ICatalogQueries, CatalogQueries>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderQueries, OrderQueries>();
        services.AddScoped<IBonusTransactionRepository, BonusTransactionRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IFavoriteRepository, FavoriteRepository>();
        services.AddScoped<ICourierRepository, CourierRepository>();
        services.AddScoped<ITrackingQueries, TrackingQueries>();
        services.AddScoped<IReportDataSource, ReportDataSource>();
        services.AddScoped<IAdminQueries, AdminQueries>();
        services.AddSingleton<RouteSimulator>();
        services.AddSingleton<IRoutingService, SimulatedRoutingAdapter>();
        services.AddScoped<INotificationQueries, NotificationQueries>();
        services.AddScoped<ILoyaltyQueries, LoyaltyQueries>();
        services.AddScoped<IDeliveryTariffRepository, DeliveryTariffRepository>();
        services.AddSingleton<IDeliveryTariffProvider, DeliveryTariffProvider>();
        services.AddSingleton<FakeLiqPayClient>();
        services.AddSingleton<IPaymentGateway, LiqPayGatewayAdapter>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));
        services.Configure<CatalogOptions>(configuration.GetSection(CatalogOptions.SectionName));
        services.Configure<OrderingOptions>(configuration.GetSection(OrderingOptions.SectionName));
        services.Configure<TrackingOptions>(configuration.GetSection(TrackingOptions.SectionName));
        services.Configure<LoyaltyOptions>(configuration.GetSection(LoyaltyOptions.SectionName));
        services.Configure<FakeLiqPayOptions>(configuration.GetSection(FakeLiqPayOptions.SectionName));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IRestaurantClock, RestaurantClock>();

        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<DatabaseSeeder>();

        return services;
    }
}
