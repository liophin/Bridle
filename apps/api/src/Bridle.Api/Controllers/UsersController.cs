using Bridle.Api.Authorization;
using Bridle.Api.Contracts;
using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Models;
using Bridle.Application.Features.Users;
using Bridle.Application.Features.Users.Commands.CreateUser;
using Bridle.Application.Features.Users.Commands.SetUserActive;
using Bridle.Application.Features.Users.Commands.UpdateUser;
using Bridle.Application.Features.Users.Queries.GetUser;
using Bridle.Application.Features.Users.Queries.ListUsers;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Bridle.Api.Controllers;

/// <summary>Panel users. Users are deactivated, never deleted, so they stay on the audit trail.</summary>
[Route("api/users")]
[Tags("Users")]
public sealed class UsersController(ISender sender) : ApiControllerBase
{
    public sealed record CreateUserRequest(string Email, string DisplayName, string Password, Guid RoleId);

    public sealed record UpdateUserRequest(string DisplayName, Guid RoleId);

    public sealed record SetActiveRequest(bool IsActive);

    [HttpGet]
    [HasPermission(Permissions.Users.Read)]
    public async Task<ActionResult<ApiResponse<PagedResult<UserDto>>>> List(
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        [FromQuery] string? search,
        [FromQuery] string? sort,
        [FromQuery] bool? isActive,
        [FromQuery] Guid? roleId,
        CancellationToken cancellationToken) =>
        Respond(await sender.Send(new ListUsersQuery(page, pageSize, search, sort, isActive, roleId), cancellationToken));

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Users.Read)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UserDto>>> Get(Guid id, CancellationToken cancellationToken) =>
        Respond(await sender.Send(new GetUserQuery(id), cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.Users.Write)]
    [ProducesResponseType<ApiResponse<UserDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserDto>>> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return RespondCreated(await sender.Send(
            new CreateUserCommand(request.Email, request.DisplayName, request.Password, request.RoleId), cancellationToken));
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Users.Write)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserDto>>> Update(Guid id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Respond(await sender.Send(new UpdateUserCommand(id, request.DisplayName, request.RoleId), cancellationToken));
    }

    [HttpPut("{id:guid}/active")]
    [HasPermission(Permissions.Users.Write)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<UserDto>>> SetActive(Guid id, SetActiveRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Respond(await sender.Send(new SetUserActiveCommand(id, request.IsActive), cancellationToken));
    }
}
