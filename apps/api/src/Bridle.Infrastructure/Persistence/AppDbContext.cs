using System.Linq.Expressions;
using Bridle.Application.Common.Interfaces;
using Bridle.Domain.Auditing;
using Bridle.Domain.Common;
using Bridle.Domain.Identity;
using Bridle.Domain.Notes;
using Microsoft.EntityFrameworkCore;

namespace Bridle.Infrastructure.Persistence;

/// <summary>
/// The only DbContext. Mappings live in <c>Configurations/</c>, one class per entity. Audit columns, audit entries
/// and soft delete are applied by <see cref="Interceptors.AuditingInterceptor"/> when changes are saved, and every
/// read of an <see cref="AuditableEntity"/> skips deleted rows through the <see cref="QueryFilters.SoftDelete"/> filter.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<Note> Notes => Set<Note>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(type => typeof(AuditableEntity).IsAssignableFrom(type.ClrType) && type.BaseType is null))
        {
            var parameter = Expression.Parameter(entityType.ClrType, "entity");
            var notDeleted = Expression.Lambda(
                Expression.Not(Expression.Property(parameter, nameof(AuditableEntity.IsDeleted))),
                parameter);
            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(QueryFilters.SoftDelete, notDeleted);
        }
    }
}

/// <summary>
/// Names of the global query filters. Lift one explicitly where a deleted row must be seen:
/// <c>query.IgnoreQueryFilters([QueryFilters.SoftDelete])</c>.
/// </summary>
public static class QueryFilters
{
    public const string SoftDelete = "SoftDelete";
}
