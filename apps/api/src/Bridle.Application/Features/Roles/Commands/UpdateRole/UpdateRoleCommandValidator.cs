using FluentValidation;

namespace Bridle.Application.Features.Roles.Commands.UpdateRole;

public sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RoleRules.Name(RuleFor(command => command.Name));
        RoleRules.PermissionList(RuleFor(command => command.Permissions));
    }
}
