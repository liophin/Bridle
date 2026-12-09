using System.Diagnostics.CodeAnalysis;

namespace Bridle.Application.Common.Models;

/// <summary>
/// The outcome of a handler: a value or an <see cref="Error"/>, never both. Expected failures (not found, conflict,
/// forbidden) travel as a result; exceptions are reserved for what the handler could not foresee.
/// </summary>
public sealed class Result<T>
{
    private Result(T? value, Error? error)
    {
        Value = value;
        Error = error;
    }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public T? Value { get; }

    public Error? Error { get; }

    public static Result<T> Success(T value) => new(value, null);

    public static Result<T> Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result<T>(default, error);
    }

    /// <summary>Lets a handler write <c>return NoteErrors.NotFound;</c>.</summary>
    public static implicit operator Result<T>(Error error) => Failure(error);

    /// <summary>Lets a handler write <c>return dto;</c>.</summary>
    public static implicit operator Result<T>(T value) => Success(value);
}
