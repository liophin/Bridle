using Bridle.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bridle.Infrastructure.Persistence.Configurations;

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.HasKey(role => role.Id);
        builder.Property(role => role.Name).HasMaxLength(Role.NameMaxLength);
        builder.HasIndex(role => role.Name).IsUnique().HasFilter("is_deleted = false");

        // A PostgreSQL text[]: the set is always read and written whole.
        builder.Property(role => role.Permissions);
    }
}
