using Bridle.Application.Common.Security;
using FluentValidation;

namespace Bridle.Application.Features.Auth.Commands.ChangePassword;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(command => command.CurrentPassword).NotEmpty().MaximumLength(PasswordRules.MaxLength);
        RuleFor(command => command.NewPassword)
            .StrongPassword()
            .NotEqual(command => command.CurrentPassword)
            .WithErrorCode("validation.password_unchanged")
            .WithMessage("The new password must differ from the current one.");
    }
}
