using FoodDelivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodDelivery.Infrastructure.Persistence.Configurations;

public class DeliveryTariffConfiguration : IEntityTypeConfiguration<DeliveryTariff>
{
    public void Configure(EntityTypeBuilder<DeliveryTariff> builder)
    {
        builder.HasIndex(t => t.DeliveryType).IsUnique();
    }
}
