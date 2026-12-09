using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

namespace Bridle.Application.Features.Auth;

/// <summary>
/// Makes a change to a user's access take effect at once. Call it after the user's security stamp was rotated
/// (role change, deactivation, password change) and the change was saved.
/// </summary>
public sealed class UserSessions(IApplicationDbContext dbContext, HybridCache cache, TimeProvider clock)
{
    /// <summary>Access tokens stop working on the next request; a refresh issues one with the new permissions.</summary>
    public ValueTask InvalidateAccessTokensAsync(Guid userId, CancellationToken cancellationToken) =>
        cache.RemoveAsync(SecurityStampCache.Key(userId), cancellationToken);

    /// <summary>Ends every sign-in of the user, optionally except the refresh-token family of the current one.</summary>
    public async Task RevokeAllAsync(Guid userId, string reason, CancellationToken cancellationToken, Guid? keepFamilyId = null)
    {
        var now = clock.GetUtcNow();
        var active = await dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null && token.FamilyId != keepFamilyId)
            .ToListAsync(cancellationToken);
        foreach (var token in active)
        {
            token.Revoke(now, reason);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateAccessTokensAsync(userId, cancellationToken);
    }
}
