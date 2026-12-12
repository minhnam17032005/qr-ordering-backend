
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QROrdering.Domain.Entities.Authorization.Default;

namespace QROrdering.Infrastructure.Persistence.Configurations
{
    public class RoleDefinitionConfiguration
        : IEntityTypeConfiguration<RoleDefinition>
    {
        public void Configure(EntityTypeBuilder<RoleDefinition> builder)
        {
            // TABLE
            builder.ToTable("RoleDefinitions");

            // BASE ENTITY
            builder.ConfigureBaseEntity();

            // PROPERTIES
            builder.Property(x => x.Code)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.Description)
                .HasMaxLength(500);

            builder.Property(x => x.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            // INDEXES
            // Code là định danh ổn định của RoleDefinition.
            builder.HasIndex(x => x.Code)
                .IsUnique();
        }
    }
}
