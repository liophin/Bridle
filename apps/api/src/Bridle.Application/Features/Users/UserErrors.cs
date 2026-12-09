using Bridle.Application.Common.Models;

namespace Bridle.Application.Features.Users;

public static class UserErrors
{
    public static readonly Error NotFound = Error.NotFound("users.not_found", "The user does not exist.");

    public static readonly Error DuplicateEmail =
        Error.Conflict("users.duplicate_email", "Another user already has this email address.");

    public static readonly Error RoleNotFound = Error.Validation("users.role_not_found", "The selected role does not exist.");

    public static readonly Error CannotDeactivateSelf =
        Error.Conflict("users.cannot_deactivate_self", "You cannot deactivate your own account.");

    public static readonly Error LastAdministrator = Error.Conflict(
        "users.last_administrator",
        "This is the last active administrator. Make someone else an administrator first.");
}
