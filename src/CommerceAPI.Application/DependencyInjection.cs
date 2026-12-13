using CommerceAPI.Application.Interfaces.Services;
using CommerceAPI.Application.Services;
using CommerceAPI.Application.Validators;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CommerceAPI.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateProductValidator>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IOrderService, OrderService>();
        return services;
    }
}