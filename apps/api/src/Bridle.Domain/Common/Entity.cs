namespace Bridle.Domain.Common;

/// <summary>
/// The base of every persisted entity. Identifiers are version 7 GUIDs: unique without a database round trip,
/// sortable by creation time, and not guessable the way sequential integers are.
/// </summary>
public abstract class Entity
{
    protected Entity()
    {
        Id = Guid.CreateVersion7();
    }

    public Guid Id { get; protected init; }
}
