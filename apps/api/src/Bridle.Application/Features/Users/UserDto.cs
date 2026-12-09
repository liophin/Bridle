using System.Linq.Expressions;
using Bridle.Domain.Identity;

namespace Bridle.Application.Features.Users;

public sealed record UserDto(
    Guid Id,
    string Email,
    string DisplayName,
    Guid RoleId,
    string RoleName,
    bool IsActive,
    DateTimeOffset? LastSignInAt,
    DateTimeOffset CreatedAt)
{
    /// <summary>The projection queries use; the password hash and security stamp are never read.</summary>
    public static readonly Expression<Func<User, UserDto>> Projection = user => new UserDto(
        user.Id,
        user.Email,
        user.DisplayName,
        user.RoleId,
        user.Role!.Name,
        user.IsActive,
        user.LastSignInAt,
        user.CreatedAt);
}
