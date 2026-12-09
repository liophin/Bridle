using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Notes.Commands.UpdateNote;

/// <summary>Replaces every editable field of a note.</summary>
public sealed record UpdateNoteCommand(Guid Id, string Title, string? Content, bool IsPinned) : IRequest<Result<NoteDto>>;
