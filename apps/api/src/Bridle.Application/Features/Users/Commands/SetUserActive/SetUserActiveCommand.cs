using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Users.Commands.SetUserActive;

/// <summary>
/// Activates or deactivates a user. Deactivation signs the user out everywhere at once; users are never deleted,
/// so their name stays on the audit trail.
/// </summary>
public sealed record SetUserActiveCommand(Guid Id, bool IsActive) : IRequest<Result<UserDto>>;
