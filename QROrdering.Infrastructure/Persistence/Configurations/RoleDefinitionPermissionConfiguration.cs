
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QROrdering.Domain.Entities.Authorization.Default;

namespace QROrdering.Infrastructure.Persistence.Configurations
{
    public class RoleDefinitionPermissionConfiguration
        : IEntityTypeConfiguration<RoleDefinitionPermission>
    {
        public void Configure(
            EntityTypeBuilder<RoleDefinitionPermission> builder)
        {
            // TABLE
            builder.ToTable("RoleDefinitionPermissions");

            // PRIMARY KEY
            builder.HasKey(x => new
            {
                x.RoleDefinitionId,
                x.PermissionId
            });

            // RELATIONSHIPS
            builder.HasOne(x => x.RoleDefinition)
                .WithMany(x => x.RoleDefinitionPermissions)
                .HasForeignKey(x => x.RoleDefinitionId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(x => x.Permission)
                .WithMany(x => x.RoleDefinitionPermissions)
                .HasForeignKey(x => x.PermissionId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
