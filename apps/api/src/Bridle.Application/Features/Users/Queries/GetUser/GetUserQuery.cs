using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Users.Queries.GetUser;

public sealed record GetUserQuery(Guid Id) : IRequest<Result<UserDto>>;
