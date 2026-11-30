using FoodDelivery.Application.Auth;
using FoodDelivery.Application.Cart;
using FoodDelivery.Application.Catalog;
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
        return services;
    }
}
