using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Notes.Queries.GetNote;

public sealed record GetNoteQuery(Guid Id) : IRequest<Result<NoteDto>>;
