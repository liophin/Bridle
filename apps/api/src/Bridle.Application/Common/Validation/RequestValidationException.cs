namespace Bridle.Application.Common.Validation;

/// <summary>Thrown by the validation pipeline; the API answers 400 <c>validation.failed</c> with per-field details.</summary>
public sealed class RequestValidationException : Exception
{
    public RequestValidationException(IReadOnlyDictionary<string, FieldError[]> errors)
        : base("One or more fields are invalid.")
    {
        Errors = errors;
    }

    public RequestValidationException()
        : this(new Dictionary<string, FieldError[]>())
    {
    }

    public RequestValidationException(string message)
        : base(message)
    {
        Errors = new Dictionary<string, FieldError[]>();
    }

    public RequestValidationException(string message, Exception innerException)
        : base(message, innerException)
    {
        Errors = new Dictionary<string, FieldError[]>();
    }

    /// <summary>camelCase field path (<c>title</c>, <c>items[0].name</c>) to the reasons it was refused.</summary>
    public IReadOnlyDictionary<string, FieldError[]> Errors { get; }
}
