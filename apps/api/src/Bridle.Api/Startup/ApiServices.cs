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
            .AddControllers(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = InvalidModelState);
        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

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
