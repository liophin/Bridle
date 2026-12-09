using Bridle.Api.Contracts;
using Bridle.Api.RateLimiting;
using Bridle.Application.Features.Auth;
using Bridle.Application.Features.Auth.Commands.ChangePassword;
using Bridle.Application.Features.Auth.Commands.Login;
using Bridle.Application.Features.Auth.Commands.Logout;
using Bridle.Application.Features.Auth.Commands.RefreshSession;
using Bridle.Application.Features.Auth.Queries.GetCurrentUser;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Bridle.Api.Controllers;

/// <summary>Sign-in, session renewal and sign-out. The access token is returned in the body, the refresh token only as a cookie.</summary>
[Route("api/auth")]
[Tags("Auth")]
public sealed class AuthController(ISender sender) : ApiControllerBase
{
    public sealed record LoginRequest(string Email, string Password);

    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<ActionResult<ApiResponse<AuthSession>>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var result = await sender.Send(new LoginCommand(request.Email, request.Password), cancellationToken);
        return IssueSession(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<ActionResult<ApiResponse<AuthSession>>> Refresh(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RefreshSessionCommand(RefreshCookie.Read(Request)), cancellationToken);
        if (!result.IsSuccess)
        {
            RefreshCookie.Clear(Response);
        }

        return IssueSession(result);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Logout(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LogoutCommand(RefreshCookie.Read(Request)), cancellationToken);
        RefreshCookie.Clear(Response);
        return RespondNoContent(result);
    }

    /// <summary>Changes the caller's password, ends their other sessions and returns a fresh one for this browser.</summary>
    [HttpPost("password")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<AuthSession>>> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return IssueSession(await sender.Send(new ChangePasswordCommand(request.CurrentPassword, request.NewPassword), cancellationToken));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<CurrentUserDto>>> Me(CancellationToken cancellationToken) =>
        Respond(await sender.Send(new GetCurrentUserQuery(), cancellationToken));

    private ActionResult<ApiResponse<AuthSession>> IssueSession(Application.Common.Models.Result<IssuedSession> result)
    {
        if (!result.IsSuccess)
        {
            return Failure(result.Error);
        }

        var signIn = result.Value!;
        RefreshCookie.Write(Response, signIn.RefreshToken, signIn.RefreshTokenExpiresAt);
        return Ok(ApiResponse<AuthSession>.Ok(signIn.Session));
    }
}
