using Bridle.Application.Common.Security;
using Bridle.Domain.Identity;
using FluentValidation;

namespace Bridle.Application.Features.Users.Commands.CreateUser;

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty().MaximumLength(User.EmailMaxLength).EmailAddress();
        RuleFor(command => command.DisplayName).NotEmpty().MaximumLength(User.DisplayNameMaxLength);
        RuleFor(command => command.Password).StrongPassword();
        RuleFor(command => command.RoleId).NotEmpty();
    }
}
