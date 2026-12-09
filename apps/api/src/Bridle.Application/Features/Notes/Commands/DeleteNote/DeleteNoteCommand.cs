using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Notes.Commands.DeleteNote;

/// <summary>Soft-deletes a note: it disappears from every read but stays in the database and the audit trail.</summary>
public sealed record DeleteNoteCommand(Guid Id) : IRequest<Result<Unit>>;
