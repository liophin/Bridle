using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using Bridle.Domain.Notes;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Notes.Queries.ListNotes;

public sealed class ListNotesQueryHandler(IApplicationDbContext dbContext)
    : IRequestHandler<ListNotesQuery, Result<PagedResult<NoteDto>>>
{
    public async Task<Result<PagedResult<NoteDto>>> Handle(ListNotesQuery request, CancellationToken cancellationToken)
    {
        var page = PageRequest.Create(request.Page, request.PageSize, request.Search);
        var query = dbContext.Notes.AsNoTracking();

        if (page.Search is { } term)
        {
            var lowered = term.ToLowerInvariant();

            // Translated to SQL lower() and strpos(); the culture-aware overloads the analyzers ask for cannot be.
#pragma warning disable CA1304, CA1311, CA1862
            query = query.Where(note =>
                note.Title.ToLower().Contains(lowered) || (note.Content != null && note.Content.ToLower().Contains(lowered)));
#pragma warning restore CA1304, CA1311, CA1862
        }

        if (request.IsPinned is { } pinned)
        {
            query = query.Where(note => note.IsPinned == pinned);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await Order(query, request.Sort)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(NoteDto.Projection)
            .ToListAsync(cancellationToken);

        return new PagedResult<NoteDto>(items, total, page.Page, page.PageSize);
    }

    private static IOrderedQueryable<Note> Order(IQueryable<Note> query, string? sort)
    {
        var (key, descending) = PageRequest.ParseSort(sort, "createdat", defaultDescending: true);
        var pinnedFirst = query.OrderByDescending(note => note.IsPinned);

        // Id last: a stable order, so a row never appears on two pages.
        var ordered = (key, descending) switch
        {
            ("title", false) => pinnedFirst.ThenBy(note => note.Title),
            ("title", true) => pinnedFirst.ThenByDescending(note => note.Title),
            ("updatedat", false) => pinnedFirst.ThenBy(note => note.UpdatedAt ?? note.CreatedAt),
            ("updatedat", true) => pinnedFirst.ThenByDescending(note => note.UpdatedAt ?? note.CreatedAt),
            (_, false) => pinnedFirst.ThenBy(note => note.CreatedAt),
            (_, true) => pinnedFirst.ThenByDescending(note => note.CreatedAt)
        };
        return ordered.ThenBy(note => note.Id);
    }
}
