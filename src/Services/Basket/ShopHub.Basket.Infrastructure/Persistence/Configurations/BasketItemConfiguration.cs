using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopHub.Basket.Domain.Entities;

namespace ShopHub.Basket.Infrastructure.Persistence.Configurations;

public sealed class BasketItemConfiguration
    : IEntityTypeConfiguration<BasketItem>
{
    public void Configure(
        EntityTypeBuilder<BasketItem> builder)
    {
        builder.ToTable("BasketItems", table =>
        {
            table.HasCheckConstraint(
                "CK_BasketItems_Quantity",
                "[Quantity] >= 1 AND [Quantity] <= 99");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.ProductId)
            .IsRequired();

        builder.Property(x => x.Quantity)
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.BasketId,
            x.ProductId
        })
        .IsUnique();
    }
}