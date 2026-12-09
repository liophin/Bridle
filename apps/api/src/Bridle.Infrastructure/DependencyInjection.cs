using Bridle.Application.Common.Interfaces;
using Bridle.Infrastructure.Authentication;
using Bridle.Infrastructure.Persistence;
using Bridle.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Bridle.Infrastructure;

public static class DependencyInjection
{
    public const string DatabaseConnectionName = "Database";
    public const string RedisConnectionName = "Redis";

    /// <summary>Persistence, authentication services, caching, outbound HTTP and health checks.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton(TimeProvider.System);

        AddPersistence(services, configuration);
        AddAuthenticationServices(services, configuration);
        AddCaching(services, configuration);

        // Every outbound HttpClient gets retries with jitter, a circuit breaker and timeouts.
        services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler());

        return services;
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));
        services.Configure<BootstrapOptions>(configuration.GetSection(BootstrapOptions.SectionName));

        // Read when the context is first built, not here: tooling (OpenAPI generation, EF design time) can build the
        // host without a database.
        services.AddScoped<AuditingInterceptor>();
        services.AddDbContext<AppDbContext>((provider, options) => options
            .UseNpgsql(
                configuration.GetConnectionString(DatabaseConnectionName)
                    ?? throw new InvalidOperationException($"ConnectionStrings:{DatabaseConnectionName} is not set."),
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(provider.GetRequiredService<AuditingInterceptor>()));
        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<DatabaseInitializer>();

        var healthChecks = services.AddHealthChecks();
        if (configuration.GetConnectionString(DatabaseConnectionName) is { Length: > 0 } database)
        {
            healthChecks.AddNpgSql(database, name: "database", failureStatus: HealthStatus.Unhealthy, tags: ["ready"]);
        }
    }

    private static void AddAuthenticationServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
    }

    private static void AddCaching(IServiceCollection services, IConfiguration configuration)
    {
        // HybridCache: an in-process L1 always, and Redis as a shared L2 when a connection string is set. Without
        // Redis every instance simply keeps its own cache.
        if (configuration.GetConnectionString(RedisConnectionName) is { Length: > 0 } redis)
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redis;
                options.InstanceName = "bridle:";
            });
            services.AddHealthChecks().AddRedis(redis, name: "redis", failureStatus: HealthStatus.Degraded, tags: ["ready"]);
        }

        services.AddHybridCache(options =>
        {
            options.DefaultEntryOptions = new Microsoft.Extensions.Caching.Hybrid.HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(5),
                LocalCacheExpiration = TimeSpan.FromMinutes(1)
            };
        });
    }
}
