using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using Bridle.Application.Common.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Auth.Commands.Logout;

public sealed class LogoutCommandHandler(IApplicationDbContext dbContext, TimeProvider clock)
    : IRequestHandler<LogoutCommand, Result<Unit>>
{
    public async Task<Result<Unit>> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Unit.Value;
        }

        var hash = SecureTokens.Hash(request.RefreshToken);
        var familyId = await dbContext.RefreshTokens
            .Where(candidate => candidate.TokenHash == hash)
            .Select(candidate => (Guid?)candidate.FamilyId)
            .FirstOrDefaultAsync(cancellationToken);
        if (familyId is null)
        {
            return Unit.Value;
        }

        var now = clock.GetUtcNow();
        var active = await dbContext.RefreshTokens
            .Where(candidate => candidate.FamilyId == familyId && candidate.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in active)
        {
            token.Revoke(now, "signed_out");
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
