using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace Bridle.Application.Features.Notes.Commands.DeleteNote;

public sealed class DeleteNoteCommandHandler(IApplicationDbContext dbContext, HybridCache cache)
    : IRequestHandler<DeleteNoteCommand, Result<Unit>>
{
    public async Task<Result<Unit>> Handle(DeleteNoteCommand request, CancellationToken cancellationToken)
    {
        var note = await dbContext.Notes.FirstOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (note is null)
        {
            return NoteErrors.NotFound;
        }

        // Remove() becomes a soft delete when the changes are saved (AuditingInterceptor).
        dbContext.Notes.Remove(note);
        await dbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveAsync(NoteCache.Key(note.Id), cancellationToken);
        return Unit.Value;
    }
}
