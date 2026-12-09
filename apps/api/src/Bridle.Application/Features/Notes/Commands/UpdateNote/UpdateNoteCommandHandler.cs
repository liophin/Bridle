using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace Bridle.Application.Features.Notes.Commands.UpdateNote;

public sealed class UpdateNoteCommandHandler(IApplicationDbContext dbContext, HybridCache cache)
    : IRequestHandler<UpdateNoteCommand, Result<NoteDto>>
{
    public async Task<Result<NoteDto>> Handle(UpdateNoteCommand request, CancellationToken cancellationToken)
    {
        var note = await dbContext.Notes.FirstOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (note is null)
        {
            return NoteErrors.NotFound;
        }

        note.Update(request.Title, request.Content, request.IsPinned);
        await dbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveAsync(NoteCache.Key(note.Id), cancellationToken);
        return NoteDto.From(note);
    }
}
