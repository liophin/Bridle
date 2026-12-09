using Bridle.Domain.Common;

namespace Bridle.Domain.Identity;

/// <summary>
/// A person who signs in to the admin panel. The password hash is produced outside the domain; the entity only
/// stores it. <see cref="SecurityStamp"/> changes whenever every issued session must stop working.
/// </summary>
public sealed class User : AuditableEntity
{
    public const int EmailMaxLength = 256;
    public const int DisplayNameMaxLength = 100;

    private User()
    {
    }

    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string SecurityStamp { get; private set; } = NewStamp();
    public bool IsActive { get; private set; } = true;
    public Guid RoleId { get; private set; }
    public Role? Role { get; private set; }
    public DateTimeOffset? LastSignInAt { get; private set; }

    public static User Create(string email, string displayName, string passwordHash, Guid roleId) => new()
    {
        Email = NormalizeEmail(email),
        DisplayName = Guard.NotBlank(displayName, nameof(DisplayName), DisplayNameMaxLength),
        PasswordHash = Guard.NotBlank(passwordHash, nameof(PasswordHash), 1024),
        RoleId = roleId
    };

    /// <summary>Emails are compared case-insensitively, so they are stored in one canonical form.</summary>
    public static string NormalizeEmail(string? email) =>
        Guard.NotBlank(email, nameof(Email), EmailMaxLength).ToLowerInvariant();

    public void ChangePassword(string passwordHash)
    {
        PasswordHash = Guard.NotBlank(passwordHash, nameof(PasswordHash), 1024);
        RotateSecurityStamp();
    }

    /// <summary>Stores the same password under newer hashing parameters; existing sessions stay valid.</summary>
    public void UpgradePasswordHash(string passwordHash) =>
        PasswordHash = Guard.NotBlank(passwordHash, nameof(PasswordHash), 1024);

    public void UpdateProfile(string displayName) =>
        DisplayName = Guard.NotBlank(displayName, nameof(DisplayName), DisplayNameMaxLength);

    /// <summary>Moves the user to another role. Issued tokens carry the old permissions, so they stop working.</summary>
    public void AssignRole(Guid roleId)
    {
        if (roleId == RoleId)
        {
            return;
        }

        RoleId = roleId;
        RotateSecurityStamp();
    }

    public void Activate() => IsActive = true;

    public void Deactivate()
    {
        IsActive = false;
        RotateSecurityStamp();
    }

    public void RecordSignIn(DateTimeOffset now) => LastSignInAt = now;

    /// <summary>Invalidates every access token issued so far; refresh tokens are revoked separately.</summary>
    public void RotateSecurityStamp() => SecurityStamp = NewStamp();

    private static string NewStamp() => Guid.NewGuid().ToString("N");
}
