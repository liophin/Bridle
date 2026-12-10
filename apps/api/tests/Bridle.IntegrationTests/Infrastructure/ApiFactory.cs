using Bridle.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Respawn;
using Testcontainers.PostgreSql;

namespace Bridle.IntegrationTests.Infrastructure;

/// <summary>
/// The API under test, on a real PostgreSQL. The database comes from, in order:
/// <list type="number">
///   <item><c>BRIDLE_TEST_POSTGRES</c>: a connection string to a server you already run. A database named after a
///   fresh GUID is created on it and removed afterwards; the database the string names is never touched.</item>
///   <item>Testcontainers: a throwaway <c>postgres</c> container (needs Docker).</item>
/// </list>
/// When neither is available the tests are skipped with the reason, unless <c>BRIDLE_TEST_REQUIRE_DATABASE=true</c>
/// (set in CI), which turns that into a failure.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@example.test";
    public const string AdminPassword = "integration-tests-password";

    private const string ServerVariable = "BRIDLE_TEST_POSTGRES";
    private const string RequireVariable = "BRIDLE_TEST_REQUIRE_DATABASE";

    private PostgreSqlContainer? _container;
    private bool _ownsDatabase;
    private string _connectionString = string.Empty;
    private Respawner? _respawner;

    /// <summary>Why the database could not be provided, or null when it is ready.</summary>
    public string? UnavailableReason { get; private set; }

    public async ValueTask InitializeAsync()
    {
        try
        {
            _connectionString = await ProvisionAsync();
        }
        catch (Exception exception) when (!string.Equals(Environment.GetEnvironmentVariable(RequireVariable), "true", StringComparison.OrdinalIgnoreCase))
        {
            UnavailableReason =
                $"No PostgreSQL for integration tests: set {ServerVariable} or start Docker. ({exception.GetType().Name}: {exception.Message})";
            return;
        }

        // Building the server runs Program: migrations and the seed happen here.
        _ = Server;

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["public"],
            TablesToIgnore = ["__ef_migrations_history"]
        });
    }

    /// <summary>Empties every table and seeds again, so each test starts from the same state.</summary>
    public async Task ResetDatabaseAsync()
    {
        if (_respawner is null)
        {
            return;
        }

        await using (var connection = new NpgsqlConnection(_connectionString))
        {
            await connection.OpenAsync();
            await _respawner.ResetAsync(connection);
        }

        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().SeedAsync();
    }

    /// <summary>Creates a user whose role holds exactly <paramref name="permissions"/>, for authorization tests.</summary>
    public async Task CreateUserAsync(string email, string password, params string[] permissions)
    {
        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<Bridle.Application.Common.Interfaces.IPasswordHasher>();
        var role = Bridle.Domain.Identity.Role.Create($"role-{Guid.NewGuid():N}", permissions);
        dbContext.Roles.Add(role);
        dbContext.Users.Add(Bridle.Domain.Identity.User.Create(email, email, hasher.Hash(password), role.Id));
        await dbContext.SaveChangesAsync();
    }

    /// <summary>Runs <paramref name="query"/> against the database directly, bypassing the API.</summary>
    public async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", _connectionString);
        builder.UseSetting("ConnectionStrings:Redis", string.Empty);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Jwt:SigningKey", "integration-tests-only-signing-key-0123456789");
        builder.UseSetting("Bootstrap:AdminEmail", AdminEmail);
        builder.UseSetting("Bootstrap:AdminPassword", AdminPassword);
        builder.UseSetting("RateLimiting:Enabled", "false");
        // Strict by default, so reuse detection is tested as such; RefreshGraceTests turns the window on.
        builder.UseSetting("Auth:RefreshReuseGraceSeconds", "0");
        builder.ConfigureLogging(logging => logging.ClearProviders());
    }

    public override async ValueTask DisposeAsync()
    {
        if (_ownsDatabase && UnavailableReason is null)
        {
            // The database this fixture created for itself; nothing else lives in it.
            await using var scope = Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();

        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    private async Task<string> ProvisionAsync()
    {
        if (Environment.GetEnvironmentVariable(ServerVariable) is { Length: > 0 } server)
        {
            // Migrations create the database on first start; it is named after a fresh GUID.
            _ownsDatabase = true;
            var builder = new NpgsqlConnectionStringBuilder(server) { Database = $"bridle_tests_{Guid.NewGuid():N}" };
            await using var probe = new NpgsqlConnection(server);
            await probe.OpenAsync();
            return builder.ConnectionString;
        }

        _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
        await _container.StartAsync();
        return _container.GetConnectionString();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollectionDefinition : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
