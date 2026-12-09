namespace Bridle.Api.Contracts;

/// <summary>An error inside the envelope. <see cref="Code"/> is the stable contract; <see cref="Message"/> is English.</summary>
public sealed record ApiError(string Code, string Message, object? Details = null);

/// <summary>
/// The envelope of every response, success or failure: <c>{ success, data, error }</c>. Clients branch on
/// <c>success</c> and, on failure, on <c>error.code</c>.
/// </summary>
public sealed record ApiResponse<T>(bool Success, T? Data, ApiError? Error)
{
    public static ApiResponse<T> Ok(T data) => new(true, data, null);
}

/// <summary>Failure envelopes, which carry no data.</summary>
public static class ApiResponse
{
    public static ApiResponse<object> Fail(string code, string message, object? details = null) =>
        new(false, null, new ApiError(code, message, details));
}
