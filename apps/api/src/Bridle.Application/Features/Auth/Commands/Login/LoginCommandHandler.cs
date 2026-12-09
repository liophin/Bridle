using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using Bridle.Domain.Identity;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Auth.Commands.Login;

public sealed class LoginCommandHandler(
    IApplicationDbContext dbContext,
    IPasswordHasher passwordHasher,
    SessionIssuer sessions,
    TimeProvider clock)
    : IRequestHandler<LoginCommand, Result<IssuedSession>>
{
    // A real hash of a random password, computed once: verifying against it costs what a real check costs.
    private static string? s_dummyHash;

    public async Task<Result<IssuedSession>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        var user = await dbContext.Users
            .Include(candidate => candidate.Role)
            .FirstOrDefaultAsync(candidate => candidate.Email == email, cancellationToken);

        if (user is null)
        {
            // Spend the same time as a real check, so response timing does not reveal which emails exist.
            s_dummyHash ??= passwordHasher.Hash(Guid.NewGuid().ToString("N"));
            passwordHasher.Verify(s_dummyHash, request.Password, out _);
            return AuthErrors.InvalidCredentials;
        }

        if (!passwordHasher.Verify(user.PasswordHash, request.Password, out var needsRehash) || !user.IsActive)
        {
            return AuthErrors.InvalidCredentials;
        }

        if (needsRehash)
        {
            user.UpgradePasswordHash(passwordHasher.Hash(request.Password));
        }

        user.RecordSignIn(clock.GetUtcNow());
        var result = sessions.Issue(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        return result;
    }
}
