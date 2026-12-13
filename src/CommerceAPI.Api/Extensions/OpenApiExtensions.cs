using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace CommerceAPI.Api.Extensions;

public static class OpenApiExtensions
{
    public static IServiceCollection AddCustomOpenApi(
        this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, context, cancellationToken) =>
            {
                document.Components ??= new OpenApiComponents();

                document.Components.SecuritySchemes ??=
                    new Dictionary<string, IOpenApiSecurityScheme>();

                document.Components.SecuritySchemes["Bearer"] =
                    new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.Http,
                        Scheme = "bearer",
                        BearerFormat = "JWT",
                        Description = "JWT Access Token"
                    };

                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, cancellationToken) =>
            {
                var metadata = context.Description
                    .ActionDescriptor.EndpointMetadata;

                var allowAnonymous =
                    metadata.OfType<IAllowAnonymous>().Any();

                var requiresAuthorization =
                    metadata.OfType<IAuthorizeData>().Any();

                if (requiresAuthorization && !allowAnonymous)
                {
                    operation.Security ??=
                        new List<OpenApiSecurityRequirement>();

                    operation.Security.Add(
                        new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference(
                                "Bearer", context.Document)] = []
                        });
                }

                return Task.CompletedTask;
            });
        });

        return services;
    }
}