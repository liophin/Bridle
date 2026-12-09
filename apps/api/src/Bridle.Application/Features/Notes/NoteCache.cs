namespace Bridle.Application.Features.Notes;

/// <summary>
/// Cache keys of the Notes feature. A single note is cached on read; every command that changes it removes the key,
/// so a reader never sees a stale note for longer than the in-flight request.
/// </summary>
public static class NoteCache
{
    public static string Key(Guid id) => $"notes:{id:N}";
}
