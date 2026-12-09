using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Users.Commands.UpdateUser;

/// <summary>Changes a user's name and role. The email is the sign-in name and stays as it was created.</summary>
public sealed record UpdateUserCommand(Guid Id, string DisplayName, Guid RoleId) : IRequest<Result<UserDto>>;
