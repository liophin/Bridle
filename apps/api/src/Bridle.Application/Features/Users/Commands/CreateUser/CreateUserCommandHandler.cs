using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using Bridle.Domain.Identity;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Users.Commands.CreateUser;

public sealed class CreateUserCommandHandler(IApplicationDbContext dbContext, IPasswordHasher passwordHasher)
    : IRequestHandler<CreateUserCommand, Result<UserDto>>
{
    public async Task<Result<UserDto>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email);
        if (await dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            return UserErrors.DuplicateEmail;
        }

        if (!await dbContext.Roles.AnyAsync(role => role.Id == request.RoleId, cancellationToken))
        {
            return UserErrors.RoleNotFound;
        }

        var user = User.Create(email, request.DisplayName, passwordHasher.Hash(request.Password), request.RoleId);
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await dbContext.Users.AsNoTracking()
            .Where(candidate => candidate.Id == user.Id)
            .Select(UserDto.Projection)
            .SingleAsync(cancellationToken);
    }
}
