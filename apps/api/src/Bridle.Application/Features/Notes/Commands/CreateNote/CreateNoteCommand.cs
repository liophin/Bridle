using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Notes.Commands.CreateNote;

public sealed record CreateNoteCommand(string Title, string? Content, bool IsPinned) : IRequest<Result<NoteDto>>;
