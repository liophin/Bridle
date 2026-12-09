using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Auth.Commands.Logout;

/// <summary>Ends the sign-in the refresh token belongs to. Always succeeds, so it cannot be used to probe tokens.</summary>
public sealed record LogoutCommand(string? RefreshToken) : IRequest<Result<Unit>>;
