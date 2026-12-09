using Bridle.Domain.Identity;

namespace Bridle.Application.Features.Auth;

/// <summary>The signed-in user as the client sees it.</summary>
public sealed record CurrentUserDto(Guid Id, string Email, string DisplayName, string Role, IReadOnlyList<string> Permissions)
{
    public static CurrentUserDto From(User user) => new(
        user.Id,
        user.Email,
        user.DisplayName,
        user.Role?.Name ?? string.Empty,
        user.Role?.Permissions ?? []);
}

/// <summary>What the client keeps in memory: a short-lived access token and who it belongs to.</summary>
public sealed record AuthSession(string AccessToken, DateTimeOffset ExpiresAt, CurrentUserDto User);

/// <summary>
/// A session plus the refresh token that renews it. The API returns <see cref="Session"/> in the body and puts the
/// refresh token in an HttpOnly cookie, so script on the page can never read it.
/// </summary>
public sealed record IssuedSession(AuthSession Session, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt, Guid RefreshTokenId);

/// <summary>Bound from the <c>Auth</c> configuration section.</summary>
public sealed class AuthSessionOptions
{
    public const string SectionName = "Auth";

    /// <summary>How long a refresh token (and so a signed-in browser) stays valid without use.</summary>
    public int RefreshTokenDays { get; set; } = 14;
}
