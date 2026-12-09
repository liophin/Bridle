using System.Globalization;
using System.Text.Json.Serialization;
using FluentValidation.Results;

namespace Bridle.Application.Common.Validation;

/// <summary>
/// One reason a field was refused. <see cref="Params"/> carries the values a translated message interpolates,
/// such as <c>{ "max": 200 }</c>. The submitted value itself never leaves the server.
/// </summary>
public sealed record FieldError(
    string Code,
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyDictionary<string, object>? Params = null)
{
    public static FieldError From(ValidationFailure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        var code = CodeOf(failure.ErrorCode);
        var parameters = ParamsOf(failure.FormattedMessagePlaceholderValues);
        return new FieldError(code, failure.ErrorMessage, parameters.Count > 0 ? parameters : null);
    }

    private static string CodeOf(string? errorCode) => errorCode switch
    {
        { } custom when custom.StartsWith("validation.", StringComparison.Ordinal) => custom,
        "NotEmptyValidator" or "NotNullValidator" => ValidationCodes.Required,
        "MaximumLengthValidator" => ValidationCodes.MaxLength,
        "MinimumLengthValidator" => ValidationCodes.MinLength,
        "LengthValidator" or "ExactLengthValidator" => ValidationCodes.Length,
        "EmailValidator" => ValidationCodes.Email,
        "InclusiveBetweenValidator" or "ExclusiveBetweenValidator" => ValidationCodes.Range,
        "GreaterThanValidator" or "GreaterThanOrEqualValidator" => ValidationCodes.GreaterThan,
        "LessThanValidator" or "LessThanOrEqualValidator" => ValidationCodes.LessThan,
        "RegularExpressionValidator" => ValidationCodes.Format,
        _ => ValidationCodes.Invalid
    };

    private static Dictionary<string, object> ParamsOf(Dictionary<string, object>? placeholders)
    {
        var result = new Dictionary<string, object>(StringComparer.Ordinal);
        if (placeholders is null)
        {
            return result;
        }

        foreach (var (key, value) in placeholders)
        {
            var name = key switch
            {
                "MaxLength" => "max",
                "MinLength" => "min",
                "ComparisonValue" => "value",
                "From" => "from",
                "To" => "to",
                _ => null
            };

            // FluentValidation reports -1 / 0 for the bound a rule did not set.
            if (name is not null && value is int number && number > 0)
            {
                result[name] = number;
            }
            else if (name is not null && value is not null and not int)
            {
                result[name] = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
            }
        }

        return result;
    }
}
