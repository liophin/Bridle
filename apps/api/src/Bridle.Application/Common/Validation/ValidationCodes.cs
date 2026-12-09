namespace Bridle.Application.Common.Validation;

/// <summary>
/// The stable codes a field can be refused with. Clients translate these; the English message is for logs and
/// tools. A rule that needs its own code sets <c>WithErrorCode("validation.something")</c>.
/// </summary>
public static class ValidationCodes
{
    public const string Failed = "validation.failed";
    public const string Required = "validation.required";
    public const string MaxLength = "validation.max_length";
    public const string MinLength = "validation.min_length";
    public const string Length = "validation.length";
    public const string Email = "validation.email";
    public const string Range = "validation.range";
    public const string GreaterThan = "validation.greater_than";
    public const string LessThan = "validation.less_than";
    public const string Format = "validation.format";
    public const string Invalid = "validation.invalid";
}
