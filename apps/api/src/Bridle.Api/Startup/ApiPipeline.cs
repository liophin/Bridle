using Bridle.Api.Contracts;
using Bridle.Api.Middleware;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Scalar.AspNetCore;

namespace Bridle.Api.Startup;

public static class ApiPipeline
{
    public static WebApplication UseApi(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // First: everything below reads the scheme or the client address.
        app.UseForwardedHeaders();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.UseStatusCodePages(WriteEmptyStatusAsync);

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        app.UseAuthentication();
        app.UseAuthorization();

        // After authentication, so a signed-in caller is limited per account rather than per address.
        app.UseRateLimiter();

        app.MapControllers();
        app.MapHealthEndpoints();
        return app;
    }

    private static void MapHealthEndpoints(this WebApplication app)
    {
        // Liveness runs no checks: a database outage must not make an orchestrator kill a healthy process.
        app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false }).DisableRateLimiting();

        // Readiness: the dependencies this instance needs to serve requests.
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains("ready"),
            ResponseWriter = WriteHealthAsync
        }).DisableRateLimiting();

        // Which build is answering. GIT_SHA is set by the image build; anything else says "unknown".
        app.MapGet("/version", () => Results.Json(new
        {
            version = Environment.GetEnvironmentVariable("GIT_SHA") is { Length: > 0 } sha ? sha : "unknown"
        })).ExcludeFromDescription();
    }

    private static Task WriteHealthAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(entry => new { name = entry.Key, status = entry.Value.Status.ToString() })
        });
    }

    /// <summary>A bare 404 or 405 (no route matched) gets the envelope too.</summary>
    private static async Task WriteEmptyStatusAsync(StatusCodeContext context)
    {
        var response = context.HttpContext.Response;
        if (response.HasStarted || response.ContentLength > 0)
        {
            return;
        }

        var (code, message) = response.StatusCode switch
        {
            StatusCodes.Status404NotFound => ("route.not_found", "No endpoint matches this path."),
            StatusCodes.Status405MethodNotAllowed => ("route.method_not_allowed", "This endpoint does not accept that method."),
            _ => ("http.error", "The request could not be processed.")
        };
        await response.WriteAsJsonAsync(ApiResponse.Fail(code, message));
    }
}
