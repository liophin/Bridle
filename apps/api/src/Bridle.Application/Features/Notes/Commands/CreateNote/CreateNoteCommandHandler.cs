using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using Bridle.Domain.Notes;
using MediatR;

namespace Bridle.Application.Features.Notes.Commands.CreateNote;

public sealed class CreateNoteCommandHandler(IApplicationDbContext dbContext)
    : IRequestHandler<CreateNoteCommand, Result<NoteDto>>
{
    public async Task<Result<NoteDto>> Handle(CreateNoteCommand request, CancellationToken cancellationToken)
    {
        var note = Note.Create(request.Title, request.Content, request.IsPinned);
        dbContext.Notes.Add(note);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoteDto.From(note);
    }
}
