using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodDelivery.Infrastructure.Persistence.Configurations;

public class CourierConfiguration : IEntityTypeConfiguration<Courier>
{
    public void Configure(EntityTypeBuilder<Courier> builder)
    {
        builder.HasIndex(c => c.UserId).IsUnique();
        builder.HasOne(c => c.User).WithOne().HasForeignKey<Courier>(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
