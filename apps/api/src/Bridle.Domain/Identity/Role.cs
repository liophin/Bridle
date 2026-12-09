using Bridle.Domain.Common;

namespace Bridle.Domain.Identity;

/// <summary>A named set of permission codes (<c>area.action</c>). A user has exactly one role.</summary>
public sealed class Role : AuditableEntity
{
    public const int NameMaxLength = 64;

    private Role()
    {
    }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Sorted, distinct permission codes. Replaced as a whole by <see cref="SetPermissions"/>.</summary>
    public string[] Permissions { get; private set; } = [];

    public static Role Create(string name, IEnumerable<string> permissions)
    {
        var role = new Role { Name = Guard.NotBlank(name, nameof(Name), NameMaxLength) };
        role.SetPermissions(permissions);
        return role;
    }

    public void Rename(string name) => Name = Guard.NotBlank(name, nameof(Name), NameMaxLength);

    public void SetPermissions(IEnumerable<string> permissions)
    {
        ArgumentNullException.ThrowIfNull(permissions);
        Permissions = permissions
            .Where(permission => !string.IsNullOrWhiteSpace(permission))
            .Select(permission => permission.Trim())
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }
}
