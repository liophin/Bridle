using Bridle.Application.Common.Models;
using MediatR;

namespace Bridle.Application.Features.Auth.Commands.ChangePassword;

/// <summary>
/// Changes the signed-in user's own password. Every other session ends; the caller gets a fresh one, so the
/// browser that made the change stays signed in.
/// </summary>
public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword) : IRequest<Result<IssuedSession>>;
