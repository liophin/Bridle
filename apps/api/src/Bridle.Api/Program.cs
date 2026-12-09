var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.MapGet("/health", () => Results.Ok());

await app.RunAsync();

/// <summary>Exposed so integration tests can boot the host with <c>WebApplicationFactory&lt;Program&gt;</c>.</summary>
public partial class Program;
