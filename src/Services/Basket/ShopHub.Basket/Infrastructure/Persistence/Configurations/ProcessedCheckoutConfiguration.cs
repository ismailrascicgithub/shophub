using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopHub.Basket.Domain.Entities;

namespace ShopHub.Basket.Infrastructure.Persistence.Configurations;

public sealed class ProcessedCheckoutConfiguration
    : IEntityTypeConfiguration<ProcessedCheckout>
{
    public void Configure(
        EntityTypeBuilder<ProcessedCheckout> builder)
    {
        builder.ToTable("ProcessedCheckouts");

        builder.HasKey(value => value.OrderId);

        builder.Property(value => value.OrderId)
            .ValueGeneratedNever();

        builder.Property(value => value.ProcessedAt)
            .IsRequired();
    }
}