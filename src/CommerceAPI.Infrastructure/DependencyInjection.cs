using System.Text;
using CommerceAPI.Application.Interfaces;
using CommerceAPI.Application.Interfaces.Repositories;
using CommerceAPI.Infrastructure.Persistence;
using CommerceAPI.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using CommerceAPI.Application.Interfaces.Security;
using CommerceAPI.Application.Interfaces.Services;
using CommerceAPI.Infrastructure.Caching;
using CommerceAPI.Infrastructure.Security;
using StackExchange.Redis;

namespace CommerceAPI.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var redisConnectionString =
            configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException(
                "Redis connection string is missing.");

        var redisOptions =
            ConfigurationOptions.Parse(redisConnectionString);

        redisOptions.AbortOnConnectFail = false;

        services.AddStackExchangeRedisCache(options =>

        {
            options.ConfigurationOptions = redisOptions;

            options.InstanceName = "commerce:";
        });

        services.AddSingleton<IConnectionMultiplexer>(_ =>
            ConnectionMultiplexer.Connect(redisOptions));
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<ICacheService, RedisCacheService>();
        services.AddScoped<
            ITokenBlacklistService,
            RedisTokenBlacklistService>();
        services.AddScoped<
            IDistributedLockService,
            RedisDistributedLockService>();
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection")
            )
        );
        services.AddScoped<DatabaseSeeder>();
        services.Configure<AdminSettings>(
            configuration.GetSection("AdminSettings"));
        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection("JwtSettings"))
            .Validate(x => Encoding.UTF8.GetByteCount(x.SecretKey) >= 32,
                "JWT SecretKey en az 32 byte olmalıdır.")
            .Validate(x => !string.IsNullOrWhiteSpace(x.Issuer))
            .Validate(x => !string.IsNullOrWhiteSpace(x.Audience))
            .Validate(x => x.AccessTokenExpirationMinutes > 0)
            .Validate(x => x.RefreshTokenExpirationDays > 0)
            .ValidateOnStart();

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        return services;
    }
}