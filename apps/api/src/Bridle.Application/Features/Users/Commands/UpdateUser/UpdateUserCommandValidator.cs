using Bridle.Domain.Identity;
using FluentValidation;

namespace Bridle.Application.Features.Users.Commands.UpdateUser;

public sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.DisplayName).NotEmpty().MaximumLength(User.DisplayNameMaxLength);
        RuleFor(command => command.RoleId).NotEmpty();
    }
}
