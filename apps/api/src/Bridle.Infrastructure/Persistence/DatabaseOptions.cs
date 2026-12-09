namespace Bridle.Infrastructure.Persistence;

/// <summary>Bound from the <c>Database</c> section.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>
    /// Apply pending migrations when the API starts. Convenient for local development and the demo compose file;
    /// production runs <c>dotnet Bridle.Api.dll migrate</c> as its own deploy step instead.
    /// </summary>
    public bool MigrateOnStartup { get; set; }
}

/// <summary>Bound from the <c>Bootstrap</c> section: the first administrator, created only while no user exists.</summary>
public sealed class BootstrapOptions
{
    public const string SectionName = "Bootstrap";

    public string? AdminEmail { get; set; }

    public string? AdminPassword { get; set; }

    public string AdminDisplayName { get; set; } = "Administrator";
}
