using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Users.Commands.CreateUser;

/// <summary>Creates an active user with an initial password the administrator hands over.</summary>
public sealed record CreateUserCommand(string Email, string DisplayName, string Password, Guid RoleId) : IRequest<Result<UserDto>>;
