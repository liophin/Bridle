using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Auth.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : IRequest<Result<IssuedSession>>;
