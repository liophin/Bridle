using Bridle.Api.Authorization;
using Bridle.Api.Contracts;
using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Models;
using Bridle.Application.Features.Roles;
using Bridle.Application.Features.Roles.Commands.CreateRole;
using Bridle.Application.Features.Roles.Commands.DeleteRole;
using Bridle.Application.Features.Roles.Commands.UpdateRole;
using Bridle.Application.Features.Roles.Queries.ListPermissions;
using Bridle.Application.Features.Roles.Queries.ListRoles;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Bridle.Api.Controllers;

/// <summary>Roles and the permissions they grant.</summary>
[Route("api/roles")]
[Tags("Roles")]
public sealed class RolesController(ISender sender) : ApiControllerBase
{
    public sealed record RoleRequest(string Name, IReadOnlyList<string> Permissions);

    [HttpGet]
    [HasPermission(Permissions.Roles.Read)]
    public async Task<ActionResult<ApiResponse<PagedResult<RoleDto>>>> List(
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        [FromQuery] string? search,
        CancellationToken cancellationToken) =>
        Respond(await sender.Send(new ListRolesQuery(page, pageSize, search), cancellationToken));

    [HttpGet("permissions")]
    [HasPermission(Permissions.Roles.Read)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<string>>>> ListPermissions(CancellationToken cancellationToken) =>
        Respond(await sender.Send(new ListPermissionsQuery(), cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.Roles.Write)]
    [ProducesResponseType<ApiResponse<RoleDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RoleDto>>> Create(RoleRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return RespondCreated(await sender.Send(new CreateRoleCommand(request.Name, request.Permissions), cancellationToken));
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Roles.Write)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RoleDto>>> Update(Guid id, RoleRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Respond(await sender.Send(new UpdateRoleCommand(id, request.Name, request.Permissions), cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.Roles.Write)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        RespondNoContent(await sender.Send(new DeleteRoleCommand(id), cancellationToken));
}
