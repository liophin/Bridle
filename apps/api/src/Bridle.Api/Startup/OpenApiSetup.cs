using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Bridle.Api.Startup;

/// <summary>
/// The OpenAPI document the typed frontend client is generated from. Served at <c>/openapi/v1.json</c> and browsable
/// with Scalar at <c>/scalar</c> in Development only.
/// </summary>
public static class OpenApiSetup
{
    public const string DocumentName = "v1";

    public static IServiceCollection AddBridleOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(DocumentName, options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Bridle API",
                    Version = "v1",
                    Description = "Every response is wrapped in { success, data, error }. Errors carry a stable error.code."
                };
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "The accessToken returned by /api/auth/login or /api/auth/refresh."
                };
                document.Security ??= [];
                document.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
                return Task.CompletedTask;
            });
        });

        return services;
    }
}
