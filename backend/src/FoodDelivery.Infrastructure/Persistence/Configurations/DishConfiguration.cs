using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodDelivery.Infrastructure.Persistence.Configurations;

public class DishConfiguration : IEntityTypeConfiguration<Dish>
{
    public void Configure(EntityTypeBuilder<Dish> builder)
    {
        builder.Property(d => d.Name).HasMaxLength(200).IsRequired();
        builder.Property(d => d.ImageUrl).HasMaxLength(512);
        builder.HasOne(d => d.Restaurant).WithMany(r => r.Dishes).HasForeignKey(d => d.RestaurantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(d => d.Category).WithMany(c => c.Dishes).HasForeignKey(d => d.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(d => d.Price);
    }
}
