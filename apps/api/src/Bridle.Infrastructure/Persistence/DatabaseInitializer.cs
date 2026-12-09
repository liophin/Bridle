using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Interfaces;
using Bridle.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Bridle.Infrastructure.Persistence;

/// <summary>
/// Brings the database to the state the code expects: migrations (when asked), the built-in administrator role with
/// every current permission, and the bootstrap administrator while the database has no user yet.
/// </summary>
public sealed partial class DatabaseInitializer(
    AppDbContext dbContext,
    IPasswordHasher passwordHasher,
    IOptions<BootstrapOptions> bootstrap,
    ILogger<DatabaseInitializer> logger)
{
    public const string AdministratorRole = "Administrator";

    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        var pending = (await dbContext.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count == 0)
        {
            LogUpToDate(logger);
            return;
        }

        LogApplying(logger, pending.Count, pending);
        await dbContext.Database.MigrateAsync(cancellationToken);
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var administrator = await dbContext.Roles.FirstOrDefaultAsync(role => role.Name == AdministratorRole, cancellationToken);
        if (administrator is null)
        {
            administrator = Role.Create(AdministratorRole, Permissions.All);
            dbContext.Roles.Add(administrator);
        }
        else if (!administrator.Permissions.SequenceEqual(Permissions.All))
        {
            // A permission added in code reaches the administrator on the next start.
            administrator.SetPermissions(Permissions.All);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (await dbContext.Users.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var settings = bootstrap.Value;
        if (string.IsNullOrWhiteSpace(settings.AdminEmail) || string.IsNullOrWhiteSpace(settings.AdminPassword))
        {
            LogNoBootstrapAdmin(logger);
            return;
        }

        dbContext.Users.Add(User.Create(
            settings.AdminEmail,
            settings.AdminDisplayName,
            passwordHasher.Hash(settings.AdminPassword),
            administrator.Id));
        await dbContext.SaveChangesAsync(cancellationToken);
        LogBootstrapAdmin(logger, settings.AdminEmail);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Database schema is up to date")]
    private static partial void LogUpToDate(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying {Count} migration(s): {Migrations}")]
    private static partial void LogApplying(ILogger logger, int count, IReadOnlyList<string> migrations);

    [LoggerMessage(Level = LogLevel.Warning, Message = "No user exists and Bootstrap:AdminEmail / Bootstrap:AdminPassword are not set; nobody can sign in")]
    private static partial void LogNoBootstrapAdmin(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Created the bootstrap administrator {Email}")]
    private static partial void LogBootstrapAdmin(ILogger logger, string email);
}
