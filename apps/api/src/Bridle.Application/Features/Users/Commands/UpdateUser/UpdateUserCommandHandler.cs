using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using Bridle.Application.Features.Auth;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Users.Commands.UpdateUser;

public sealed class UpdateUserCommandHandler(IApplicationDbContext dbContext, UserSessions sessions)
    : IRequestHandler<UpdateUserCommand, Result<UserDto>>
{
    public async Task<Result<UserDto>> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        if (!await dbContext.Roles.AnyAsync(role => role.Id == request.RoleId, cancellationToken))
        {
            return UserErrors.RoleNotFound;
        }

        var roleChanges = user.RoleId != request.RoleId;
        if (roleChanges && await AdministratorGuard.IsLastActiveAdministratorAsync(dbContext, user.Id, cancellationToken))
        {
            return UserErrors.LastAdministrator;
        }

        user.UpdateProfile(request.DisplayName);
        user.AssignRole(request.RoleId);
        await dbContext.SaveChangesAsync(cancellationToken);

        if (roleChanges)
        {
            // The user's tokens carry the old permissions; the next request refreshes into the new ones.
            await sessions.InvalidateAccessTokensAsync(user.Id, cancellationToken);
        }

        return await dbContext.Users.AsNoTracking()
            .Where(candidate => candidate.Id == user.Id)
            .Select(UserDto.Projection)
            .SingleAsync(cancellationToken);
    }
}
