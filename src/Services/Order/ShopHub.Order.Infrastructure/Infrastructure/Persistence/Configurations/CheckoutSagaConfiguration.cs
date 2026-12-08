using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopHub.Order.Domain.Entities;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Infrastructure.Persistence.Configurations;

public sealed class CheckoutSagaConfiguration
    : IEntityTypeConfiguration<CheckoutSaga>
{
    public void Configure(
        EntityTypeBuilder<CheckoutSaga> builder)
    {
        builder.ToTable("CheckoutSagas");

        builder.HasKey(saga => saga.Id);

        builder.Property(saga => saga.Id)
            .ValueGeneratedNever();

        builder.HasIndex(saga => saga.OrderId)
            .IsUnique();

        builder.Property(saga => saga.CurrentState)
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(saga => saga.CorrelationId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(saga => saga.RowVersion)
            .IsRowVersion();

        builder.HasOne<OrderEntity>()
            .WithOne()
            .HasForeignKey<CheckoutSaga>(
                saga => saga.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(saga => saga.CurrentState);
    }
}