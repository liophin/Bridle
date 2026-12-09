using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using Bridle.Application.Features.Auth;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Roles.Commands.UpdateRole;

public sealed class UpdateRoleCommandHandler(IApplicationDbContext dbContext, UserSessions sessions, ICurrentUser currentUser)
    : IRequestHandler<UpdateRoleCommand, Result<RoleDto>>
{
    public async Task<Result<RoleDto>> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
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

        // Both the role as it is and as it would be: editing a role above you would let you strip or reshape it.
        if (!currentUser.Covers(role.Permissions) || !currentUser.Covers(request.Permissions))
        {
            return RoleErrors.ExceedsCaller;
        }

        var name = request.Name.Trim();
        if (await dbContext.Roles.AnyAsync(candidate => candidate.Name == name && candidate.Id != role.Id, cancellationToken))
        {
            return RoleErrors.DuplicateName;
        }

        var permissionsChange = !role.Permissions.SequenceEqual(request.Permissions.Distinct().Order(StringComparer.Ordinal));
        role.Rename(name);
        role.SetPermissions(request.Permissions);

        var members = await dbContext.Users.Where(user => user.RoleId == role.Id).ToListAsync(cancellationToken);
        if (permissionsChange)
        {
            // Tokens carry permissions: rotate the stamps so every member refreshes into the new set.
            members.ForEach(member => member.RotateSecurityStamp());
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        if (permissionsChange)
        {
            foreach (var member in members)
            {
                await sessions.InvalidateAccessTokensAsync(member.Id, cancellationToken);
            }
        }

        return new RoleDto(role.Id, role.Name, role.Permissions, false, members.Count);
    }
}
