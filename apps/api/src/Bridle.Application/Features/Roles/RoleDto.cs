using System.Linq.Expressions;
using Bridle.Application.Common.Authorization;
using Bridle.Domain.Identity;

namespace Bridle.Application.Features.Roles;

/// <param name="Id">The role's identifier.</param>
/// <param name="Name">Unique among live roles.</param>
/// <param name="Permissions">Sorted permission codes (<c>area.action</c>).</param>
/// <param name="IsSystem">The Administrator role: it always holds every permission and cannot be edited or deleted.</param>
/// <param name="UserCount">Users in the role, active or not.</param>
public sealed record RoleDto(Guid Id, string Name, IReadOnlyList<string> Permissions, bool IsSystem, int UserCount);

internal static class RoleProjection
{
    public static Expression<Func<Role, RoleDto>> With(IQueryable<User> users) => role => new RoleDto(
        role.Id,
        role.Name,
        role.Permissions,
        role.Name == SystemRoles.Administrator,
        users.Count(user => user.RoleId == role.Id));
}
