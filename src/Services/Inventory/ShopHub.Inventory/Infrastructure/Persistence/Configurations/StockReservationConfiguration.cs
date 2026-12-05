using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopHub.Inventory.Domain.Entities;

namespace ShopHub.Inventory.Infrastructure.Persistence.Configurations;

public sealed class StockReservationConfiguration
    : IEntityTypeConfiguration<StockReservation>
{
    public void Configure(
        EntityTypeBuilder<StockReservation> builder)
    {
        builder.ToTable("StockReservations", table =>
        {
            table.HasCheckConstraint(
                "CK_StockReservations_Quantity",
                "[Quantity] >= 1 AND [Quantity] <= 99");

            table.HasCheckConstraint(
                "CK_StockReservations_Status",
                "[Status] IN ('Reserved', 'Confirmed', 'Released')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.OrderId)
            .IsRequired();

        builder.Property(x => x.ProductId)
            .IsRequired();

        builder.Property(x => x.Quantity)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => new
        {
            x.OrderId,
            x.ProductId
        })
        .IsUnique();

        builder.HasIndex(x => new
        {
            x.ProductId,
            x.Status
        });

        builder.HasOne<StockItem>()
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .HasPrincipalKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}