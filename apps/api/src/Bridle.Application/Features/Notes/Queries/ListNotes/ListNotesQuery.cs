using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Notes.Queries.ListNotes;

/// <summary>One page of notes, pinned notes first.</summary>
/// <param name="Page">1-based; clamped to at least 1.</param>
/// <param name="PageSize">Clamped to 1..100; 20 when omitted.</param>
/// <param name="Sort"><c>title</c>, <c>createdAt</c> or <c>updatedAt</c>, with a leading <c>-</c> for descending. Newest first when omitted.</param>
/// <param name="Search">Matched case-insensitively against the title and the content.</param>
/// <param name="IsPinned">Null lists pinned and unpinned notes alike.</param>
public sealed record ListNotesQuery(int? Page, int? PageSize, string? Search, string? Sort, bool? IsPinned)
    : IRequest<Result<PagedResult<NoteDto>>>;
