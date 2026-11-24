using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodDelivery.Infrastructure.Persistence.Configurations;

public class RestaurantConfiguration : IEntityTypeConfiguration<Restaurant>
{
    public void Configure(EntityTypeBuilder<Restaurant> builder)
    {
        builder.Property(r => r.Name).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Address).HasMaxLength(256).IsRequired();
        builder.Property(r => r.Rating).HasPrecision(3, 2);
        builder.Property(r => r.ImageUrl).HasMaxLength(512);
        builder.Ignore(r => r.Location);
        builder.HasIndex(r => r.Cuisine);
    }
}
