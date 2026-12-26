using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration
    : IEntityTypeConfiguration<OrderEntity>
{
    public void Configure(EntityTypeBuilder<OrderEntity> builder)
    {
        builder.ToTable("Orders");

        builder.HasKey(order => order.Id);

        builder.Property(order => order.Id)
            .ValueGeneratedNever();

        builder.Property(order => order.UserId)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(order => order.CheckoutId)
            .IsRequired();

        builder.HasIndex(order => new
        {
            order.UserId,
            order.CheckoutId
        })
        .IsUnique();

        builder.Property(order => order.BasketVersion)
            .HasMaxLength(16)
            .IsUnicode(false);

        builder.HasIndex(order => new { order.UserId, order.BasketVersion })
            .IsUnique()
            .HasFilter("[BasketVersion] IS NOT NULL AND [Status] <> 'Cancelled'");

        builder.Property(order => order.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(order => order.TotalAmount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(order => order.Currency)
            .HasMaxLength(3)
            .IsRequired();

        builder.Property<Application.PaymentOutcome>("RequestedPaymentOutcome")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(order => order.FailureReason)
            .HasMaxLength(500);

        builder.Property(order => order.CreatedAt)
            .IsRequired();

        builder.Property(order => order.UpdatedAt)
            .IsRequired();

        builder.Property(order => order.RowVersion)
            .IsRowVersion();

        builder.HasIndex(order => new
        {
            order.UserId,
            order.CreatedAt
        });

        builder.HasIndex(order => order.Status);

        builder.OwnsOne(order => order.ShippingAddress, address =>
        {
            address.Property(value => value.FullName)
                .HasColumnName("ShippingFullName")
                .HasMaxLength(150)
                .IsRequired();

            address.Property(value => value.Street)
                .HasColumnName("ShippingStreet")
                .HasMaxLength(250)
                .IsRequired();

            address.Property(value => value.City)
                .HasColumnName("ShippingCity")
                .HasMaxLength(100)
                .IsRequired();

            address.Property(value => value.PostalCode)
                .HasColumnName("ShippingPostalCode")
                .HasMaxLength(20)
                .IsRequired();

            address.Property(value => value.Country)
                .HasColumnName("ShippingCountry")
                .HasMaxLength(100)
                .IsRequired();

            address.Property(value => value.PhoneNumber)
                .HasColumnName("ShippingPhoneNumber")
                .HasMaxLength(30)
                .IsRequired();
        });

        builder.Navigation(order => order.ShippingAddress)
            .IsRequired();

        builder.HasMany(order => order.Items)
            .WithOne()
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(order => order.Items)
            .HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
