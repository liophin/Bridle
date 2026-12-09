using Bridle.Application.Common.Authorization;
using Bridle.Domain.Identity;
using FluentValidation;

namespace Bridle.Application.Features.Roles;

internal static class RoleRules
{
    public static void Name<T>(IRuleBuilder<T, string> rule) => rule.NotEmpty().MaximumLength(Role.NameMaxLength);

    /// <summary>Every code must be one the API declares; a typo would otherwise grant nothing, silently.</summary>
    public static void PermissionList<T>(IRuleBuilder<T, IReadOnlyList<string>> rule) =>
        rule.NotNull()
            .Must(permissions => permissions.All(Permissions.All.Contains))
            .WithErrorCode("validation.unknown_permission")
            .WithMessage("One or more permissions do not exist.");
}
