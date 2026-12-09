namespace Bridle.Application.Common.Authorization;

/// <summary>Roles the system itself relies on.</summary>
public static class SystemRoles
{
    /// <summary>
    /// Holds every permission, reconciled with <see cref="Permissions.All"/> at start-up. It cannot be edited or
    /// deleted, and its last active member cannot be deactivated or moved to another role.
    /// </summary>
    public const string Administrator = "Administrator";
}
