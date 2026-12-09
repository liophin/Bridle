using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Roles.Queries.ListPermissions;

public sealed class ListPermissionsQueryHandler : IRequestHandler<ListPermissionsQuery, Result<IReadOnlyList<string>>>
{
    public Task<Result<IReadOnlyList<string>>> Handle(ListPermissionsQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(Result<IReadOnlyList<string>>.Success(Permissions.All));
}
