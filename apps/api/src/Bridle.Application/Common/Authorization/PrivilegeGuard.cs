using Bridle.Application.Common.Interfaces;

namespace Bridle.Application.Common.Authorization;

/// <summary>
/// Nobody grants more than they hold. A caller may only assign a role, or build one, whose permissions are a subset
/// of their own, and may only manage users and roles that do not outrank them. This is what keeps
/// <c>users.write</c> and <c>roles.write</c> from being a path to Administrator.
/// </summary>
public static class PrivilegeGuard
{
    /// <summary>True when the caller holds every one of <paramref name="permissions"/>.</summary>
    public static bool Covers(this ICurrentUser caller, IEnumerable<string> permissions)
    {
        ArgumentNullException.ThrowIfNull(caller);
        ArgumentNullException.ThrowIfNull(permissions);
        return permissions.All(caller.HasPermission);
    }
}
