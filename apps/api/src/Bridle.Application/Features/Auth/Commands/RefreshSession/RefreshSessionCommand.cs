using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Auth.Commands.RefreshSession;

/// <summary>Exchanges a refresh token for a new session and a new refresh token. The old one stops working.</summary>
public sealed record RefreshSessionCommand(string? RefreshToken) : IRequest<Result<IssuedSession>>;
