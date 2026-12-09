using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Auth.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery : IRequest<Result<CurrentUserDto>>;
