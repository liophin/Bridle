using Bridle.Application.Common.Models;

namespace Bridle.Application.Common.Errors;

/// <summary>Errors that are not owned by any one feature.</summary>
public static class CommonErrors
{
    public static readonly Error Unauthenticated =
        Error.Unauthorized("auth.unauthenticated", "Sign in to continue.");

    public static readonly Error Forbidden =
        Error.Forbidden("auth.forbidden", "You do not have permission to do this.");

    public static readonly Error ConcurrentUpdate =
        Error.Conflict("conflict.concurrent_update", "The record was changed by someone else. Refresh and try again.");
}
