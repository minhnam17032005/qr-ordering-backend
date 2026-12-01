using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QROrdering.Domain.Entities.History;
using QROrdering.Domain.Entities.Ordering;

namespace QROrdering.Infrastructure.Persistence.Configurations
{
    public class OrderHistoryConfiguration
        : IEntityTypeConfiguration<OrderHistory>
    {
        public void Configure(EntityTypeBuilder<OrderHistory> builder)
        {
            // ============================================================
            // TABLE
            // ============================================================

            builder.ToTable("OrderHistories");


            // ============================================================
            // BASE ENTITY
            // ============================================================

            builder.ConfigureBaseEntity();


            // ============================================================
            // PROPERTIES
            // ============================================================

            builder.Property(x => x.OrderStatus)
            .IsRequired();

            builder.Property(x => x.TotalAmount)
                .IsRequired()
                .HasPrecision(18, 2);

            builder.Property(x => x.OrderCreatedAt)
                .IsRequired();

            builder.Property(x => x.Note)
                .HasMaxLength(500);

            // ============================================================
            // INDEXES
            // ============================================================
            // Một Order chỉ được archive một lần trong một nhà hàng.
            builder.HasIndex(x => new
            {
                x.RestaurantId,
                x.OrderId
            })
            .IsUnique();

            // Phục vụ lọc lịch sử theo khoảng thời gian.
            builder.HasIndex(x => new
            {
                x.RestaurantId,
                x.OrderCreatedAt
            });

            // ============================================================
            // RELATIONSHIPS
            // ============================================================

            // Restaurant 1 - N OrderHistory
            builder.HasOne(x => x.Restaurant)
                .WithMany(x => x.OrderHistories)
                .HasForeignKey(x => x.RestaurantId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}