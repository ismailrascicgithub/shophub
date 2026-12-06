using Microsoft.EntityFrameworkCore;
using ShopHub.Basket.Domain.Entities;

namespace ShopHub.Basket.Infrastructure.Persistence;

public sealed class BasketDbContext(
    DbContextOptions<BasketDbContext> options)
    : DbContext(options)
{
    public DbSet<Domain.Entities.Basket> Baskets =>
        Set<Domain.Entities.Basket>();

    public DbSet<BasketItem> BasketItems =>
        Set<BasketItem>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(BasketDbContext).Assembly);
    }
    public DbSet<ProcessedCheckout> ProcessedCheckouts =>
        Set<ProcessedCheckout>();
}