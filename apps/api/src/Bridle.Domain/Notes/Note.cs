using Bridle.Domain.Common;

namespace Bridle.Domain.Notes;

/// <summary>
/// The reference entity: a short text record. Every new feature can copy its shape: private setters, a static
/// <see cref="Create"/> factory, mutators that guard their invariants, and audit/soft delete inherited from
/// <see cref="AuditableEntity"/>.
/// </summary>
public sealed class Note : AuditableEntity
{
    public const int TitleMaxLength = 200;
    public const int ContentMaxLength = 10_000;

    private Note()
    {
    }

    public string Title { get; private set; } = string.Empty;
    public string? Content { get; private set; }
    public bool IsPinned { get; private set; }

    public static Note Create(string title, string? content, bool isPinned)
    {
        var note = new Note();
        note.Update(title, content, isPinned);
        return note;
    }

    public void Update(string title, string? content, bool isPinned)
    {
        Title = Guard.NotBlank(title, nameof(Title), TitleMaxLength);
        Content = Guard.Optional(content, nameof(Content), ContentMaxLength);
        IsPinned = isPinned;
    }
}
