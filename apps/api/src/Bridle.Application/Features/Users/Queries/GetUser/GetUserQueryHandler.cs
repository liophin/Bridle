using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Users.Queries.GetUser;

public sealed class GetUserQueryHandler(IApplicationDbContext dbContext) : IRequestHandler<GetUserQuery, Result<UserDto>>
{
    public async Task<Result<UserDto>> Handle(GetUserQuery request, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.AsNoTracking()
            .Where(candidate => candidate.Id == request.Id)
            .Select(UserDto.Projection)
            .FirstOrDefaultAsync(cancellationToken);
        return user is null ? UserErrors.NotFound : user;
    }
}
