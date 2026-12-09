using Bridle.Api.Authorization;
using Bridle.Api.Contracts;
using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Models;
using Bridle.Application.Features.Notes;
using Bridle.Application.Features.Notes.Commands.CreateNote;
using Bridle.Application.Features.Notes.Commands.DeleteNote;
using Bridle.Application.Features.Notes.Commands.UpdateNote;
using Bridle.Application.Features.Notes.Queries.GetNote;
using Bridle.Application.Features.Notes.Queries.ListNotes;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Bridle.Api.Controllers;

/// <summary>The reference CRUD module. New features copy this controller's shape.</summary>
[Route("api/notes")]
[Tags("Notes")]
public sealed class NotesController(ISender sender) : ApiControllerBase
{
    public sealed record NoteRequest(string Title, string? Content, bool IsPinned);

    [HttpGet]
    [HasPermission(Permissions.Notes.Read)]
    public async Task<ActionResult<ApiResponse<PagedResult<NoteDto>>>> List(
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        [FromQuery] string? search,
        [FromQuery] string? sort,
        [FromQuery] bool? isPinned,
        CancellationToken cancellationToken) =>
        Respond(await sender.Send(new ListNotesQuery(page, pageSize, search, sort, isPinned), cancellationToken));

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Notes.Read)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<NoteDto>>> Get(Guid id, CancellationToken cancellationToken) =>
        Respond(await sender.Send(new GetNoteQuery(id), cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.Notes.Write)]
    [ProducesResponseType<ApiResponse<NoteDto>>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<NoteDto>>> Create(NoteRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return RespondCreated(await sender.Send(
            new CreateNoteCommand(request.Title, request.Content, request.IsPinned), cancellationToken));
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Notes.Write)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<NoteDto>>> Update(Guid id, NoteRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Respond(await sender.Send(
            new UpdateNoteCommand(id, request.Title, request.Content, request.IsPinned), cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.Notes.Delete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        RespondNoContent(await sender.Send(new DeleteNoteCommand(id), cancellationToken));
}
