using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopHub.Inventory.Domain.Entities;

namespace ShopHub.Inventory.Infrastructure.Persistence.Configurations;

public sealed class StockItemConfiguration
    : IEntityTypeConfiguration<StockItem>
{
    public void Configure(
        EntityTypeBuilder<StockItem> builder)
    {
        builder.ToTable("StockItems", table =>
        {
            table.HasCheckConstraint(
                "CK_StockItems_AvailableQuantity",
                "[AvailableQuantity] >= 0");

            table.HasCheckConstraint(
                "CK_StockItems_ReservedQuantity",
                "[ReservedQuantity] >= 0");

            table.HasCheckConstraint(
                "CK_StockItems_TotalQuantity",
                "CAST([AvailableQuantity] AS bigint) + [ReservedQuantity] <= 1000000");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.ProductId)
            .IsRequired();

        builder.HasIndex(x => x.ProductId)
            .IsUnique();

        builder.Property(x => x.AvailableQuantity)
            .IsRequired();

        builder.Property(x => x.ReservedQuantity)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.Ignore(x => x.TotalQuantity);
    }
}