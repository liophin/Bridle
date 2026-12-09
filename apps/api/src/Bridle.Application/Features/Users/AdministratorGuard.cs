using Bridle.Application.Common.Authorization;
using Bridle.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Features.Users;

/// <summary>Keeps at least one active administrator, so nobody can lock everyone out of the system.</summary>
internal static class AdministratorGuard
{
    /// <summary>True when <paramref name="userId"/> is the only active member of the Administrator role.</summary>
    public static async Task<bool> IsLastActiveAdministratorAsync(
        IApplicationDbContext dbContext,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var administrators = await dbContext.Users
            .Where(user => user.IsActive && user.Role!.Name == SystemRoles.Administrator)
            .Select(user => user.Id)
            .Take(2)
            .ToListAsync(cancellationToken);
        return administrators is [var only] && only == userId;
    }
}
