using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentEntity = ShopHub.Payment.Domain.Entities.Payment;

namespace ShopHub.Payment.Infrastructure.Persistence.Configurations;

public sealed class PaymentConfiguration
    : IEntityTypeConfiguration<PaymentEntity>
{
    public void Configure(EntityTypeBuilder<PaymentEntity> builder)
    {
        builder.ToTable("Payments", table =>
        {
            table.HasCheckConstraint(
                "CK_Payments_Amount",
                "[Amount] >= 0");
        });

        builder.HasKey(payment => payment.Id);

        builder.Property(payment => payment.Id)
            .ValueGeneratedNever();

        builder.Property(payment => payment.OrderId)
            .IsRequired();

        builder.HasIndex(payment => payment.OrderId)
            .IsUnique();

        builder.Property(payment => payment.UserId)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(payment => payment.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(payment => payment.Currency)
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(payment => payment.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(payment => payment.SimulateFailure)
            .IsRequired();

        builder.Property(payment => payment.TransactionReference)
            .HasMaxLength(100);

        builder.HasIndex(payment => payment.TransactionReference)
            .IsUnique()
            .HasFilter("[TransactionReference] IS NOT NULL");

        builder.Property(payment => payment.FailureReason)
            .HasMaxLength(500);

        builder.Property(payment => payment.CreatedAt)
            .IsRequired();

        builder.Property(payment => payment.RowVersion)
            .IsRowVersion();

        builder.HasIndex(payment => payment.UserId);
    }
}