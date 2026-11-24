using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodDelivery.Infrastructure.Persistence.Configurations;

public class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.Property(a => a.Label).HasMaxLength(64).IsRequired();
        builder.Property(a => a.Street).HasMaxLength(256).IsRequired();
        builder.Property(a => a.City).HasMaxLength(128).IsRequired();
        builder.Ignore(a => a.Location);
        builder.HasOne(a => a.User).WithMany(u => u.Addresses).HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
