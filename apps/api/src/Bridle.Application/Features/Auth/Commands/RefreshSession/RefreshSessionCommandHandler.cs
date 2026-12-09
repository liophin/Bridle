using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using Bridle.Application.Common.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Auth.Commands.RefreshSession;

public sealed class RefreshSessionCommandHandler(IApplicationDbContext dbContext, SessionIssuer sessions, TimeProvider clock)
    : IRequestHandler<RefreshSessionCommand, Result<IssuedSession>>
{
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

        // A token that was already exchanged is being replayed: someone holds a copy. End the whole sign-in.
        if (token.WasRotated)
        {
            await RevokeFamilyAsync(token.FamilyId, "reuse_detected", cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            return AuthErrors.InvalidRefreshToken;
        }

        if (!token.IsActive(now))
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

        var result = sessions.Issue(user, token.FamilyId);
        token.Revoke(now, "rotated", result.RefreshTokenId);
        await dbContext.SaveChangesAsync(cancellationToken);
        return result;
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
