using Bridle.Application.Common.Interfaces;
using Bridle.Application.Common.Models;
using Bridle.Domain.Identity;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Users.Queries.ListUsers;

public sealed class ListUsersQueryHandler(IApplicationDbContext dbContext)
    : IRequestHandler<ListUsersQuery, Result<PagedResult<UserDto>>>
{
    public async Task<Result<PagedResult<UserDto>>> Handle(ListUsersQuery request, CancellationToken cancellationToken)
    {
        var page = PageRequest.Create(request.Page, request.PageSize, request.Search);
        var query = dbContext.Users.AsNoTracking();

        if (page.Search is { } term)
        {
            var lowered = term.ToLowerInvariant();

            // Translated to SQL lower() and strpos(); the culture-aware overloads the analyzers ask for cannot be.
#pragma warning disable CA1304, CA1311, CA1862
            query = query.Where(user => user.Email.Contains(lowered) || user.DisplayName.ToLower().Contains(lowered));
#pragma warning restore CA1304, CA1311, CA1862
        }

        if (request.IsActive is { } active)
        {
            query = query.Where(user => user.IsActive == active);
        }

        if (request.RoleId is { } roleId)
        {
            query = query.Where(user => user.RoleId == roleId);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await Order(query, request.Sort)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(UserDto.Projection)
            .ToListAsync(cancellationToken);

        return new PagedResult<UserDto>(items, total, page.Page, page.PageSize);
    }

    private static IOrderedQueryable<User> Order(IQueryable<User> query, string? sort)
    {
        var (key, descending) = PageRequest.ParseSort(sort, "name");
        var ordered = (key, descending) switch
        {
            ("email", false) => query.OrderBy(user => user.Email),
            ("email", true) => query.OrderByDescending(user => user.Email),
            ("createdat", false) => query.OrderBy(user => user.CreatedAt),
            ("createdat", true) => query.OrderByDescending(user => user.CreatedAt),
            ("lastsigninat", false) => query.OrderBy(user => user.LastSignInAt),
            ("lastsigninat", true) => query.OrderByDescending(user => user.LastSignInAt),
            (_, false) => query.OrderBy(user => user.DisplayName),
            (_, true) => query.OrderByDescending(user => user.DisplayName)
        };
        return ordered.ThenBy(user => user.Id);
    }
}
