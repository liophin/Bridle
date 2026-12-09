using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Roles.Commands.UpdateRole;

/// <summary>Renames a role and replaces its permission set. Its users get the new permissions on their next request.</summary>
public sealed record UpdateRoleCommand(Guid Id, string Name, IReadOnlyList<string> Permissions) : IRequest<Result<RoleDto>>;
