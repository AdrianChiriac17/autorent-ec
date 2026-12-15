using AutoRent.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace AutoRent.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AdminDashboardService>();
        services.AddScoped<AdminFleetService>();
        services.AddScoped<AdminOrderService>();
        services.AddScoped<AuthService>();
        services.AddScoped<AvailabilityService>();
        services.AddScoped<CartService>();
        services.AddScoped<CheckoutService>();
        services.AddScoped<OrderService>();
        services.AddScoped<PaymentService>();
        services.AddScoped<UserAccessService>();
        services.AddScoped<UserAdminService>();
        services.AddScoped<CarFilterService>();
        services.AddScoped<CarCatalogService>();
        services.AddScoped<ReviewService>();
        services.AddScoped<WishlistService>();
        return services;
    }
}
