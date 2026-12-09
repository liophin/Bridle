using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Users.Queries.ListUsers;

/// <summary>One page of users.</summary>
/// <param name="Page">1-based; clamped to at least 1.</param>
/// <param name="PageSize">Clamped to 1..100; 20 when omitted.</param>
/// <param name="Search">Matched case-insensitively against the email and the display name.</param>
/// <param name="Sort"><c>name</c>, <c>email</c>, <c>createdAt</c> or <c>lastSignInAt</c>, with a leading <c>-</c> for descending. By name when omitted.</param>
/// <param name="IsActive">Null lists active and inactive users alike.</param>
/// <param name="RoleId">Only users of this role.</param>
public sealed record ListUsersQuery(int? Page, int? PageSize, string? Search, string? Sort, bool? IsActive, Guid? RoleId)
    : IRequest<Result<PagedResult<UserDto>>>;
