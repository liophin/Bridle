using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Security;
using Bridle.Domain.Identity;
using Microsoft.Extensions.Options;

namespace Bridle.Application.Features.Auth;

/// <summary>Issues an access token and a new refresh token for a user. The caller saves the changes.</summary>
public sealed class SessionIssuer(
    IApplicationDbContext dbContext,
    IAccessTokenIssuer accessTokens,
    TimeProvider clock,
    IOptions<AuthSessionOptions> options)
{
    /// <param name="user">The user, with <see cref="User.Role"/> loaded.</param>
    /// <param name="familyId">The chain a rotated token continues; null starts a new sign-in.</param>
    public IssuedSession Issue(User user, Guid? familyId = null)
    {
        ArgumentNullException.ThrowIfNull(user);
        var now = clock.GetUtcNow();
        var rawToken = SecureTokens.Create();
        var refreshToken = RefreshToken.Issue(
            user.Id,
            familyId ?? Guid.CreateVersion7(),
            SecureTokens.Hash(rawToken),
            now,
            TimeSpan.FromDays(options.Value.RefreshTokenDays));
        dbContext.RefreshTokens.Add(refreshToken);

        var dto = CurrentUserDto.From(user);
        var access = accessTokens.Issue(user, dto.Permissions);
        return new IssuedSession(new AuthSession(access.Token, access.ExpiresAt, dto), rawToken, refreshToken.ExpiresAt, refreshToken.Id);
    }
}
