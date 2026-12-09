using Bridle.Application.Common.Models;

namespace Bridle.Application.Features.Notes;

/// <summary>Every failure the Notes feature can report. Codes are part of the API contract: never rename one.</summary>
public static class NoteErrors
{
    public static readonly Error NotFound = Error.NotFound("notes.not_found", "The note does not exist.");
}
