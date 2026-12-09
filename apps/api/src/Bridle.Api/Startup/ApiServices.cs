using System.Text.Json;
using System.Text.Json.Serialization;
using Bridle.Api.Authorization;
using Bridle.Api.Contracts;
using Bridle.Api.RateLimiting;
using Bridle.Api.Services;
using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Validation;
using Bridle.Application.Features.Auth;
using Bridle.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Bridle.Api.Startup;

/// <summary>Everything the HTTP layer registers. Program.cs only calls these.</summary>
public static class ApiServices
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<HttpCurrentUser>();
        services.AddScoped<ICurrentUser>(provider => provider.GetRequiredService<HttpCurrentUser>());
        services.AddScoped<IRequestContext>(provider => provider.GetRequiredService<HttpCurrentUser>());
        services.Configure<AuthSessionOptions>(configuration.GetSection(AuthSessionOptions.SectionName));

        services
            .AddControllers(options =>
            {
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
                options.Conventions.Add(new SuccessResponseConvention());
            })
            .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions))
            .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = InvalidModelState);
        services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));

        services.AddBridleAuthentication();
        services.AddApiRateLimiting(configuration);
        services.AddBridleOpenApi();

        // Behind a reverse proxy (nginx in the compose file) the scheme and client address come from its headers.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        return services;
    }

    private static void AddBridleAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        // Configured from the validated JwtOptions when first used, not while registering.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwt) =>
            {
                var settings = jwt.Value;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = JwtAccessTokenIssuer.SigningKey(settings),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = BridleClaimTypes.Name,
                    RoleClaimType = BridleClaimTypes.Role
                };
                options.Events = new JwtBearerEvents { OnTokenValidated = SecurityStampValidator.ValidateAsync };
            });

        services.AddAuthorization();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, EnvelopeAuthorizationResultHandler>();
    }

    /// <summary>
    /// Enums travel as strings, and numbers only as JSON numbers: the web default also accepts "42", which makes every
    /// number in the OpenAPI document (and so in the generated client) <c>integer | string</c>.
    /// </summary>
    private static void ConfigureJson(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter());
        options.NumberHandling = JsonNumberHandling.Strict;
    }

    /// <summary>Malformed JSON or an unbindable value gets the same envelope as a validator failure.</summary>
    private static BadRequestObjectResult InvalidModelState(ActionContext context)
    {
        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => string.IsNullOrEmpty(entry.Key) ? "body" : char.ToLowerInvariant(entry.Key.TrimStart('$', '.')[0]) + entry.Key.TrimStart('$', '.')[1..],
                entry => new[] { new FieldError(ValidationCodes.Invalid, "The value could not be read.") },
                StringComparer.Ordinal);
        return new BadRequestObjectResult(ApiResponse.Fail(ValidationCodes.Failed, "One or more fields are invalid.", errors));
    }
}
