using Bridle.Domain.Common;

namespace Bridle.Domain.Auditing;

public enum AuditAction
{
    Created = 1,
    Updated = 2,
    Deleted = 3
}

/// <summary>
/// One change to an auditable entity, written automatically when changes are saved. <see cref="Changes"/> is a JSON
/// object of <c>{ property: { old, new } }</c>; secrets such as password hashes are never included.
/// </summary>
public sealed class AuditEntry : Entity
{
    private AuditEntry()
    {
    }

    public string EntityType { get; private set; } = string.Empty;
    public Guid EntityId { get; private set; }
    public AuditAction Action { get; private set; }
    public string? Changes { get; private set; }
    public Guid? UserId { get; private set; }
    public string? CorrelationId { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    public static AuditEntry Create(
        string entityType,
        Guid entityId,
        AuditAction action,
        string? changes,
        Guid? userId,
        string? correlationId,
        DateTimeOffset occurredAt) => new()
        {
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            Changes = changes,
            UserId = userId,
            CorrelationId = correlationId,
            OccurredAt = occurredAt
        };
}
