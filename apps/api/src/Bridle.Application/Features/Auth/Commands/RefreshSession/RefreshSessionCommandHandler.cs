using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using Bridle.Application.Common.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bridle.Application.Features.Auth.Commands.RefreshSession;

public sealed class RefreshSessionCommandHandler(
    IApplicationDbContext dbContext,
    SessionIssuer sessions,
    TimeProvider clock,
    IOptions<AuthSessionOptions> options)
    : IRequestHandler<RefreshSessionCommand, Result<IssuedSession>>
{
    private const string Rotated = "rotated";

    public async Task<Result<IssuedSession>> Handle(RefreshSessionCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var hash = SecureTokens.Hash(request.RefreshToken);
        var token = await dbContext.RefreshTokens.FirstOrDefaultAsync(candidate => candidate.TokenHash == hash, cancellationToken);
        if (token is null)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var now = clock.GetUtcNow();
        var replayed = token.WasRotated;
        if (replayed && !await IsLostResponseAsync(token, now, cancellationToken))
        {
            // A token that was exchanged a while ago is back: someone holds a copy. End the whole sign-in.
            await RevokeFamilyAsync(token.FamilyId, "reuse_detected", cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            return AuthErrors.InvalidRefreshToken;
        }

        if (!replayed && !token.IsActive(now))
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var user = await dbContext.Users
            .Include(candidate => candidate.Role)
            .FirstOrDefaultAsync(candidate => candidate.Id == token.UserId, cancellationToken);
        if (user is not { IsActive: true })
        {
            await RevokeFamilyAsync(token.FamilyId, "user_inactive", cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            return AuthErrors.InvalidRefreshToken;
        }

        if (replayed)
        {
            // The replacement the browser never received is retired, and this request gets a new one.
            await RevokeFamilyAsync(token.FamilyId, "superseded", cancellationToken);
        }

        var result = sessions.Issue(user, token.FamilyId);
        if (!replayed)
        {
            token.Revoke(now, Rotated, result.RefreshTokenId);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return result;
    }

    /// <summary>
    /// True when the token was rotated moments ago and its family is still signed in: the response carrying the new
    /// cookie was lost (a reload mid-refresh), not stolen.
    /// </summary>
    private async Task<bool> IsLostResponseAsync(Domain.Identity.RefreshToken token, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var grace = TimeSpan.FromSeconds(options.Value.RefreshReuseGraceSeconds);
        if (grace <= TimeSpan.Zero || token.RevocationReason != Rotated || token.RevokedAt < now - grace)
        {
            return false;
        }

        return await dbContext.RefreshTokens.AnyAsync(
            candidate => candidate.FamilyId == token.FamilyId && candidate.RevokedAt == null && candidate.ExpiresAt > now,
            cancellationToken);
    }

    private async Task RevokeFamilyAsync(Guid familyId, string reason, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var active = await dbContext.RefreshTokens
            .Where(candidate => candidate.FamilyId == familyId && candidate.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var member in active)
        {
            member.Revoke(now, reason);
        }
    }
}
