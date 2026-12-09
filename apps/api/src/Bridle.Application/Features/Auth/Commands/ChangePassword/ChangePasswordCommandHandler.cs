using Bridle.Application.Common.Errors;
using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Auth.Commands.ChangePassword;

public sealed class ChangePasswordCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser,
    IPasswordHasher passwordHasher,
    SessionIssuer sessionIssuer,
    UserSessions sessions)
    : IRequestHandler<ChangePasswordCommand, Result<IssuedSession>>
{
    public async Task<Result<IssuedSession>> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return CommonErrors.Unauthenticated;
        }

        var user = await dbContext.Users
            .Include(candidate => candidate.Role)
            .FirstOrDefaultAsync(candidate => candidate.Id == userId && candidate.IsActive, cancellationToken);
        if (user is null)
        {
            return CommonErrors.Unauthenticated;
        }

        if (!passwordHasher.Verify(user.PasswordHash, request.CurrentPassword, out _))
        {
            return AuthErrors.WrongCurrentPassword;
        }

        user.ChangePassword(passwordHasher.Hash(request.NewPassword));
        await dbContext.SaveChangesAsync(cancellationToken);
        await sessions.RevokeAllAsync(user.Id, "password_changed", cancellationToken);

        var issued = sessionIssuer.Issue(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        return issued;
    }
}
