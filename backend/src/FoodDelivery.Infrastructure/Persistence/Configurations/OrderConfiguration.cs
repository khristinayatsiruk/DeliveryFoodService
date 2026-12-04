using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodDelivery.Infrastructure.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property(o => o.DeliveryAddress).HasMaxLength(256);
        builder.Property(o => o.Comment).HasMaxLength(500);
        builder.Ignore(o => o.State);
        builder.Ignore(o => o.PendingEvents);
        builder.Ignore(o => o.DeliveryLocation);
        builder.HasIndex(o => o.Status);
        builder.HasIndex(o => o.CreatedAt);
        builder.HasOne(o => o.Customer).WithMany(u => u.Orders).HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Restaurant).WithMany().HasForeignKey(o => o.RestaurantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Courier).WithMany(c => c.Orders).HasForeignKey(o => o.CourierId).OnDelete(DeleteBehavior.SetNull);
    }
}
