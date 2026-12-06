using FoodDelivery.Application.Auth;
using FoodDelivery.Application.Cabinet;
using FoodDelivery.Application.Cart;
using FoodDelivery.Application.Catalog;
using FoodDelivery.Application.Delivery;
using FoodDelivery.Application.Events;
using FoodDelivery.Application.Favorites;
using FoodDelivery.Application.Loyalty;
using FoodDelivery.Application.Notifications;
using FoodDelivery.Application.Statistics;
using FoodDelivery.Application.Payments;
using FoodDelivery.Application.Pricing;
using FoodDelivery.Application.Orders;
using FoodDelivery.Application.Orders.Validation;
using FoodDelivery.Application.Users;
using Microsoft.Extensions.DependencyInjection;

namespace FoodDelivery.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IAdminCatalogService, AdminCatalogService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IAdminOrderService, AdminOrderService>();
        services.AddSingleton<IOrderValidator, OrderValidator>();
        services.AddScoped<ICheckoutFacade, CheckoutFacade>();
        services.AddScoped<IOrderCancellation, OrderCancellation>();
        services.AddScoped<IDeliveryStrategyFactory, DeliveryStrategyFactory>();
        services.AddScoped<IPaymentStrategyFactory, PaymentStrategyFactory>();
        services.AddSingleton(PriceCalculatorComposer.Compose());
        services.AddScoped<IDeliveryTariffService, DeliveryTariffService>();
        services.AddScoped<IOrderEventPublisher, OrderEventPublisher>();
        services.AddScoped<IOrderObserver, NotificationObserver>();
        services.AddScoped<IOrderObserver, LoyaltyObserver>();
        services.AddScoped<IOrderObserver, StatisticsObserver>();
        services.AddSingleton<ILiveOrderMetrics, LiveOrderMetrics>();
        services.AddScoped<INotificationSender, NotificationSender>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<ILoyaltyService, LoyaltyService>();
        services.AddScoped<IFavoritesService, FavoritesService>();
        services.AddScoped<ICabinetService, CabinetService>();
        return services;
    }
}
