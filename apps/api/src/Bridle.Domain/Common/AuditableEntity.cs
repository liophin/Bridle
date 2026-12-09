namespace Bridle.Domain.Common;

/// <summary>
/// An entity whose audit columns and soft delete are written by the persistence layer when changes are saved.
/// Handlers never assign these members; they only call <c>Remove</c> on the DbSet, which becomes a soft delete.
/// </summary>
public abstract class AuditableEntity : Entity
{
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public void MarkCreated(Guid? userId, DateTimeOffset now)
    {
        CreatedAt = now;
        CreatedBy = userId;
    }

    public void MarkUpdated(Guid? userId, DateTimeOffset now)
    {
        UpdatedAt = now;
        UpdatedBy = userId;
    }

    public void MarkDeleted(Guid? userId, DateTimeOffset now)
    {
        IsDeleted = true;
        DeletedAt = now;
        DeletedBy = userId;
    }
}
