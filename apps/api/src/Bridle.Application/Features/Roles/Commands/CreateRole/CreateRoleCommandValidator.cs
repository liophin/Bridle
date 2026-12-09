using FluentValidation;

namespace Bridle.Application.Features.Roles.Commands.CreateRole;

public sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RoleRules.Name(RuleFor(command => command.Name));
        RoleRules.PermissionList(RuleFor(command => command.Permissions));
    }
}
