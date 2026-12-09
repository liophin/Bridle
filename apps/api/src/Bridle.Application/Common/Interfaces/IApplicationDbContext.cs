using Bridle.Domain.Auditing;
using Bridle.Domain.Identity;
using Bridle.Domain.Notes;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Application.Common.Interfaces;

/// <summary>
/// The unit of work handlers use. It exposes EF Core sets so queries stay composable (filter, project, page in SQL);
/// the provider, the connection and the migrations stay in Infrastructure.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<AuditEntry> AuditEntries { get; }
    DbSet<Note> Notes { get; }

    DbSet<TEntity> Set<TEntity>()
        where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
