using System.Linq.Expressions;
using Bridle.Domain.Notes;

namespace Bridle.Application.Features.Notes;

public sealed record NoteDto(
    Guid Id,
    string Title,
    string? Content,
    bool IsPinned,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt)
{
    /// <summary>The projection queries use, so only these columns are read.</summary>
    public static readonly Expression<Func<Note, NoteDto>> Projection = note =>
        new NoteDto(note.Id, note.Title, note.Content, note.IsPinned, note.CreatedAt, note.UpdatedAt);

    private static readonly Func<Note, NoteDto> s_compiled = Projection.Compile();

    /// <summary>The same mapping for an entity already in memory (after a command).</summary>
    public static NoteDto From(Note note) => s_compiled(note);
}
