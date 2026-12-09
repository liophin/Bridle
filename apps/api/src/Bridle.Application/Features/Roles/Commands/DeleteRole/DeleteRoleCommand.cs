using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Roles.Commands.DeleteRole;

/// <summary>Deletes a role that no user holds. The Administrator role cannot be deleted.</summary>
public sealed record DeleteRoleCommand(Guid Id) : IRequest<Result<Unit>>;
