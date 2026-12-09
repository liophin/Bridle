using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using Bridle.Application.Features.Auth;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Users.Commands.SetUserActive;

public sealed class SetUserActiveCommandHandler(IApplicationDbContext dbContext, ICurrentUser currentUser, UserSessions sessions)
    : IRequestHandler<SetUserActiveCommand, Result<UserDto>>
{
    public async Task<Result<UserDto>> Handle(SetUserActiveCommand request, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .Include(candidate => candidate.Role)
            .FirstOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        if (!currentUser.Covers(user.Role?.Permissions ?? []))
        {
            return UserErrors.OutranksCaller;
        }

        if (request.IsActive)
        {
            user.Activate();
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        else if (user.IsActive)
        {
            if (user.Id == currentUser.UserId)
            {
                return UserErrors.CannotDeactivateSelf;
            }

            if (await AdministratorGuard.IsLastActiveAdministratorAsync(dbContext, user.Id, cancellationToken))
            {
                return UserErrors.LastAdministrator;
            }

            user.Deactivate();
            await dbContext.SaveChangesAsync(cancellationToken);
            await sessions.RevokeAllAsync(user.Id, "user_deactivated", cancellationToken);
        }

        return await dbContext.Users.AsNoTracking()
            .Where(candidate => candidate.Id == user.Id)
            .Select(UserDto.Projection)
            .SingleAsync(cancellationToken);
    }
}
