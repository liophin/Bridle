using Bridle.Application.Common.Models;

namespace Bridle.Application.Features.Auth;

public static class AuthErrors
{
    /// <summary>One message for an unknown email, a wrong password and a disabled account, so none can be told apart.</summary>
    public static readonly Error InvalidCredentials =
        Error.Unauthorized("auth.invalid_credentials", "The email or password is incorrect.");

    public static readonly Error WrongCurrentPassword =
        Error.Validation("auth.wrong_current_password", "The current password is incorrect.");

    public static readonly Error InvalidRefreshToken =
        Error.Unauthorized("auth.invalid_refresh_token", "The session has ended. Sign in again.");
}
