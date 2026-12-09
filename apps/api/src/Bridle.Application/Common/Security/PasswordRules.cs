using FluentValidation;

namespace Bridle.Application.Common.Security;

/// <summary>The password policy, shared by every validator that accepts a new password.</summary>
public static class PasswordRules
{
    public const int MinLength = 10;
    public const int MaxLength = 128;

    /// <summary>Length is what makes a password strong; composition rules mostly make it harder to remember.</summary>
    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MinimumLength(MinLength).MaximumLength(MaxLength);
}
