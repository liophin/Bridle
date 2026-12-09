using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Roles.Commands.DeleteRole;

public sealed class DeleteRoleCommandHandler(IApplicationDbContext dbContext, ICurrentUser currentUser)
    : IRequestHandler<DeleteRoleCommand, Result<Unit>>
{
    public async Task<Result<Unit>> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await dbContext.Roles.FirstOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (role is null)
        {
            return RoleErrors.NotFound;
        }

        if (role.Name == SystemRoles.Administrator)
        {
            return RoleErrors.SystemRole;
        }

        if (!currentUser.Covers(role.Permissions))
        {
            return RoleErrors.ExceedsCaller;
        }

        // Inactive and deleted users still reference the role.
        if (await dbContext.Users.IgnoreQueryFilters().AnyAsync(user => user.RoleId == role.Id, cancellationToken))
        {
            return RoleErrors.InUse;
        }

        dbContext.Roles.Remove(role);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
