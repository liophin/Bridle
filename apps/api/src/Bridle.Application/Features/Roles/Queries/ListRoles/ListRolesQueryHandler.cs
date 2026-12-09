using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Roles.Queries.ListRoles;

public sealed class ListRolesQueryHandler(IApplicationDbContext dbContext)
    : IRequestHandler<ListRolesQuery, Result<PagedResult<RoleDto>>>
{
    public async Task<Result<PagedResult<RoleDto>>> Handle(ListRolesQuery request, CancellationToken cancellationToken)
    {
        var page = PageRequest.Create(request.Page, request.PageSize, request.Search);
        var query = dbContext.Roles.AsNoTracking();
        if (page.Search is { } term)
        {
            var lowered = term.ToLowerInvariant();
#pragma warning disable CA1304, CA1311, CA1862 // translated to SQL lower() and strpos()
            query = query.Where(role => role.Name.ToLower().Contains(lowered));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(role => role.Name)
            .ThenBy(role => role.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(RoleProjection.With(dbContext.Users.IgnoreQueryFilters()))
            .ToListAsync(cancellationToken);

        return new PagedResult<RoleDto>(items, total, page.Page, page.PageSize);
    }
}
