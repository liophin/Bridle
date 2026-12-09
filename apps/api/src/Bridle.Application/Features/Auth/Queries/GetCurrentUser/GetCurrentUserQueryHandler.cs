using Bridle.Application.Common.Errors;
using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Auth.Queries.GetCurrentUser;

public sealed class GetCurrentUserQueryHandler(IApplicationDbContext dbContext, ICurrentUser currentUser)
    : IRequestHandler<GetCurrentUserQuery, Result<CurrentUserDto>>
{
    public async Task<Result<CurrentUserDto>> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return CommonErrors.Unauthenticated;
        }

        var user = await dbContext.Users
            .AsNoTracking()
            .Include(candidate => candidate.Role)
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        return user is { IsActive: true } ? CurrentUserDto.From(user) : CommonErrors.Unauthenticated;
    }
}
