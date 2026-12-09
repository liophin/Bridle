using Bridle.Domain.Identity;
using FluentValidation;

namespace Bridle.Application.Features.Auth.Commands.Login;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty().MaximumLength(User.EmailMaxLength).EmailAddress();
        RuleFor(command => command.Password).NotEmpty().MaximumLength(256);
    }
}
