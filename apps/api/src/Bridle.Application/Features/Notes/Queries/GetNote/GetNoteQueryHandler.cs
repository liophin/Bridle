using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace Bridle.Application.Features.Notes.Queries.GetNote;

public sealed class GetNoteQueryHandler(IApplicationDbContext dbContext, HybridCache cache)
    : IRequestHandler<GetNoteQuery, Result<NoteDto>>
{
    public async Task<Result<NoteDto>> Handle(GetNoteQuery request, CancellationToken cancellationToken)
    {
        // A miss is cached as null too, so repeated lookups of a bad id do not reach the database. Ids are fresh
        // GUIDs, so a cached miss can never hide a note created later.
        var note = await cache.GetOrCreateAsync(
            NoteCache.Key(request.Id),
            async token => await dbContext.Notes
                .AsNoTracking()
                .Where(candidate => candidate.Id == request.Id)
                .Select(NoteDto.Projection)
                .FirstOrDefaultAsync(token),
            cancellationToken: cancellationToken);

        return note is null ? NoteErrors.NotFound : note;
    }
}
