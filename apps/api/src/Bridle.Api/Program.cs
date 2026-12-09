using System.Reflection;
using Bridle.Api.Startup;
using Bridle.Application;
using Bridle.Infrastructure;
using Bridle.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Build-time OpenAPI generation (scripts/openapi.mjs) starts this host with no configuration and no database. It only
// reads endpoint metadata, so it gets a placeholder signing key and skips the database start-up below.
var generatingOpenApiDocument = Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
if (generatingOpenApiDocument)
{
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Jwt:SigningKey"] = "openapi-document-generation-only-never-used-for-tokens"
    });
}

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApi(builder.Configuration);

// Fail at startup, not on the first request, when a registration is broken.
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

var app = builder.Build();

// `dotnet Bridle.Api.dll migrate` applies pending migrations, seeds, and exits. The deploy runs it before the new
// version takes traffic, so a failed migration never leaves a half-started API behind.
if (args is ["migrate", ..])
{
    await using var scope = app.Services.CreateAsyncScope();
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.MigrateAsync();
    await initializer.SeedAsync();
    return;
}

if (!generatingOpenApiDocument)
{
    await using var scope = app.Services.CreateAsyncScope();
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    if (scope.ServiceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value.MigrateOnStartup)
    {
        await initializer.MigrateAsync();
    }

    await initializer.SeedAsync();
}

app.UseApi();

await app.RunAsync();

/// <summary>Exposed so integration tests can boot the host with <c>WebApplicationFactory&lt;Program&gt;</c>.</summary>
public partial class Program;
