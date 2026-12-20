using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CommerceAPI.Application.Constants;
using CommerceAPI.Application.Interfaces.Security;
using CommerceAPI.Domain.Constants;
using CommerceAPI.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;

namespace CommerceAPI.Api.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddCustomAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSettings = configuration
                              .GetSection("JwtSettings")
                              .Get<JwtSettings>()
                          ?? throw new InvalidOperationException("JWT ayarları bulunamadı.");

        services.AddAuthentication(
                JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,

                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,

                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSettings.SecretKey)
                    ),

                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },

                    NameClaimType = "sub",
                    RoleClaimType = ClaimTypes.Role,

                    ClockSkew = TimeSpan.Zero
                };

                options.Events = new JwtBearerEvents

                {
                    OnTokenValidated = async context =>

                    {
                        var tokenId = context.Principal?
                            .FindFirst(JwtRegisteredClaimNames.Jti)?
                            .Value;

                        if (string.IsNullOrWhiteSpace(tokenId))

                        {
                            context.Fail("Token ID is missing.");

                            return;
                        }

                        var blacklistService = context.HttpContext
                            .RequestServices
                            .GetRequiredService<ITokenBlacklistService>();

                        try

                        {
                            if (await blacklistService.IsRevokedAsync(tokenId))

                            {
                                context.Fail("Token has been revoked.");
                            }
                        }

                        catch (Exception ex) when (
                            ex is RedisException or TimeoutException)

                        {
                            var logger = context.HttpContext
                                .RequestServices
                                .GetRequiredService<ILoggerFactory>()
                                .CreateLogger("TokenBlacklist");

                            logger.LogError(
                                ex,
                                "Token blacklist validation failed.");

                            context.Fail("Token validation unavailable.");
                        }
                    }
                };
            });

        services.AddAuthorization(options =>

        {
            options.AddPolicy(Policies.AdminOnly, policy =>
                policy.RequireRole(Roles.Admin));

            options.AddPolicy(Policies.CustomerOnly, policy =>
                policy.RequireRole(Roles.Customer));

            options.AddPolicy(Policies.ManageProducts, policy =>
                policy.RequireRole(Roles.Admin));

            options.AddPolicy(Policies.CreateProduct, policy =>
                policy.RequireClaim(
                    Permissions.ClaimType, Permissions.ProductCreate));

            options.AddPolicy(Policies.UpdateProduct, policy =>
                policy.RequireClaim(
                    Permissions.ClaimType, Permissions.ProductUpdate));

            options.AddPolicy(Policies.DeleteProduct, policy =>
                policy.RequireClaim(
                    Permissions.ClaimType, Permissions.ProductDelete));
        });

        return services;
    }
}