using System.Globalization;
using System.Threading.RateLimiting;
using Bridle.Api.Contracts;
using Bridle.Application.Common.Authorization;
using Microsoft.AspNetCore.RateLimiting;

namespace Bridle.Api.RateLimiting;

/// <summary>Bound from the <c>RateLimiting</c> section.</summary>
public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimiting";

    public bool Enabled { get; set; } = true;

    /// <summary>Sign-in and refresh attempts per client address per minute.</summary>
    public int AuthPerMinute { get; set; } = 10;

    /// <summary>All requests per signed-in user (or per address when anonymous) per minute.</summary>
    public int GeneralPerMinute { get; set; } = 300;
}

public static class RateLimitPolicies
{
    /// <summary>For anonymous credential endpoints: login and refresh.</summary>
    public const string Auth = "auth";

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(RateLimitOptions.SectionName).Get<RateLimitOptions>() ?? new RateLimitOptions();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                await context.HttpContext.Response.WriteAsJsonAsync(
                    ApiResponse.Fail("rate_limit.exceeded", "Too many requests. Wait a moment and try again."),
                    cancellationToken);
            };

            // Registered even when limiting is off: an endpoint naming a missing policy would fail.
            options.AddPolicy(Auth, context =>
                Window(settings.Enabled, $"auth:{AddressOf(context)}", settings.AuthPerMinute));

            if (settings.Enabled)
            {
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    Window(true, $"general:{ClientOf(context)}", settings.GeneralPerMinute));
            }
        });

        return services;
    }

    private static string AddressOf(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static string ClientOf(HttpContext context) =>
        context.User.FindFirst(BridleClaimTypes.Subject)?.Value is { Length: > 0 } subject ? $"user:{subject}" : $"ip:{AddressOf(context)}";

    private static RateLimitPartition<string> Window(bool enabled, string key, int permitLimit) =>
        enabled
            ? RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            })
            : RateLimitPartition.GetNoLimiter(key);
}
