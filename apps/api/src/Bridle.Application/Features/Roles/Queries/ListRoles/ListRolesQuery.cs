using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Roles.Queries.ListRoles;

/// <summary>One page of roles, by name. Roles are few, so the panel asks for the largest page and gets them all.</summary>
public sealed record ListRolesQuery(int? Page, int? PageSize, string? Search) : IRequest<Result<PagedResult<RoleDto>>>;
