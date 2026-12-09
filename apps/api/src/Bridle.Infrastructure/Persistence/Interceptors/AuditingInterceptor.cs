using System.Text.Json;
using Bridle.Application.Common.Interfaces;
using Bridle.Domain.Auditing;
using Bridle.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Bridle.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Before every save: stamps the audit columns of <see cref="AuditableEntity"/> rows, turns a delete into a soft
/// delete, and writes one <see cref="AuditEntry"/> per change in the same transaction. Handlers never do any of this
/// by hand.
/// </summary>
public sealed class AuditingInterceptor(ICurrentUser currentUser, IRequestContext requestContext, TimeProvider clock)
    : SaveChangesInterceptor
{
    /// <summary>Properties that never appear in an audit entry: secrets, and the audit columns themselves.</summary>
    private static readonly HashSet<string> s_excluded = new(StringComparer.Ordinal)
    {
        "PasswordHash",
        "SecurityStamp",
        nameof(AuditableEntity.CreatedAt),
        nameof(AuditableEntity.CreatedBy),
        nameof(AuditableEntity.UpdatedAt),
        nameof(AuditableEntity.UpdatedBy),
        nameof(AuditableEntity.IsDeleted),
        nameof(AuditableEntity.DeletedAt),
        nameof(AuditableEntity.DeletedBy)
    };

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = clock.GetUtcNow();
        var userId = currentUser.UserId;
        var correlationId = requestContext.CorrelationId;
        var entries = new List<AuditEntry>();

        foreach (var entry in context.ChangeTracker.Entries<AuditableEntity>().ToList())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.MarkCreated(userId, now);
                    entries.Add(Entry(entry, AuditAction.Created, Snapshot(entry), userId, correlationId, now));
                    break;

                case EntityState.Modified:
                    var changes = Changes(entry);
                    if (changes.Count == 0)
                    {
                        break;
                    }

                    entry.Entity.MarkUpdated(userId, now);
                    entries.Add(Entry(entry, AuditAction.Updated, changes, userId, correlationId, now));
                    break;

                case EntityState.Deleted:
                    // Rows are never removed: the delete becomes an update of the soft-delete columns only.
                    entry.State = EntityState.Unchanged;
                    entry.Entity.MarkDeleted(userId, now);
                    entries.Add(Entry(entry, AuditAction.Deleted, null, userId, correlationId, now));
                    break;

                case EntityState.Detached:
                case EntityState.Unchanged:
                default:
                    break;
            }
        }

        context.Set<AuditEntry>().AddRange(entries);
    }

    private static AuditEntry Entry(
        EntityEntry<AuditableEntity> entry,
        AuditAction action,
        Dictionary<string, object?>? changes,
        Guid? userId,
        string? correlationId,
        DateTimeOffset now) =>
        AuditEntry.Create(
            entry.Metadata.ClrType.Name,
            entry.Entity.Id,
            action,
            changes is null ? null : JsonSerializer.Serialize(changes),
            userId,
            correlationId,
            now);

    private static Dictionary<string, object?> Snapshot(EntityEntry entry) =>
        entry.Properties
            .Where(property => !s_excluded.Contains(property.Metadata.Name) && !property.Metadata.IsPrimaryKey())
            .ToDictionary(property => property.Metadata.Name, property => property.CurrentValue, StringComparer.Ordinal);

    private static Dictionary<string, object?> Changes(EntityEntry entry) =>
        entry.Properties
            .Where(property => property.IsModified
                && !s_excluded.Contains(property.Metadata.Name)
                && !Equals(property.OriginalValue, property.CurrentValue))
            .ToDictionary(
                property => property.Metadata.Name,
                property => (object?)new { old = property.OriginalValue, @new = property.CurrentValue },
                StringComparer.Ordinal);
}
