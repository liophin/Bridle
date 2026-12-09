using Bridle.Application.Common.Models;

namespace Bridle.Application.Features.Roles;

public static class RoleErrors
{
    public static readonly Error NotFound = Error.NotFound("roles.not_found", "The role does not exist.");

    public static readonly Error DuplicateName = Error.Conflict("roles.duplicate_name", "Another role already has this name.");

    public static readonly Error SystemRole =
        Error.Conflict("roles.system_role", "The Administrator role always holds every permission and cannot be changed.");

    public static readonly Error ExceedsCaller = Error.Forbidden(
        "roles.exceeds_caller",
        "You can only grant, or edit roles with, permissions you hold yourself.");

    public static readonly Error InUse = Error.Conflict("roles.in_use", "Move the users of this role to another role first.");
}
