namespace Bridle.Application.Common.Models;

/// <summary>
/// A failure a handler reports. <see cref="Code"/> is the stable, dotted contract clients branch on and translate
/// (<c>notes.not_found</c>); <see cref="Message"/> is English for logs and tools; <see cref="Details"/> is an optional
/// machine-readable payload.
/// </summary>
public sealed record Error(string Code, string Message, ErrorType Type, object? Details = null)
{
    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);

    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);

    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);

    public Error WithDetails(object details) => this with { Details = details };
}
