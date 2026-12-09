using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Roles.Commands.CreateRole;

public sealed record CreateRoleCommand(string Name, IReadOnlyList<string> Permissions) : IRequest<Result<RoleDto>>;
