using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using Bridle.Domain.Identity;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Roles.Commands.CreateRole;

public sealed class CreateRoleCommandHandler(IApplicationDbContext dbContext, ICurrentUser currentUser)
    : IRequestHandler<CreateRoleCommand, Result<RoleDto>>
{
    public async Task<Result<RoleDto>> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.Covers(request.Permissions))
        {
            return RoleErrors.ExceedsCaller;
        }

        var name = request.Name.Trim();
        if (await dbContext.Roles.AnyAsync(role => role.Name == name, cancellationToken))
        {
            return RoleErrors.DuplicateName;
        }

        var role = Role.Create(name, request.Permissions);
        dbContext.Roles.Add(role);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new RoleDto(role.Id, role.Name, role.Permissions, false, 0);
    }
}
