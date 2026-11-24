using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodDelivery.Infrastructure.Persistence.Configurations;

public class DeliveryTrackingPointConfiguration : IEntityTypeConfiguration<DeliveryTrackingPoint>
{
    public void Configure(EntityTypeBuilder<DeliveryTrackingPoint> builder)
    {
        builder.ToTable("delivery_tracking");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).UseIdentityAlwaysColumn();
        builder.HasIndex(t => new { t.OrderId, t.RecordedAt });
        builder.HasOne(t => t.Order).WithMany(o => o.TrackingPoints).HasForeignKey(t => t.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(t => t.Courier).WithMany().HasForeignKey(t => t.CourierId).OnDelete(DeleteBehavior.Cascade);
    }
}
