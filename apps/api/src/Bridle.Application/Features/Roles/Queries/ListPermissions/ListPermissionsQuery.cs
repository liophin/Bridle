using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Roles.Queries.ListPermissions;

/// <summary>Every permission code the API declares, for the role editor.</summary>
public sealed record ListPermissionsQuery : IRequest<Result<IReadOnlyList<string>>>;
