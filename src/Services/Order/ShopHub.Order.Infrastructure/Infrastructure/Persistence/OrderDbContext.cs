using Microsoft.EntityFrameworkCore;
using ShopHub.Order.Domain.Entities;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Infrastructure.Persistence;

public sealed class OrderDbContext(
    DbContextOptions<OrderDbContext> options)
    : DbContext(options)
{
    public DbSet<OrderEntity> Orders =>
        Set<OrderEntity>();

    public DbSet<OrderItem> OrderItems =>
        Set<OrderItem>();

    public DbSet<CheckoutSaga> CheckoutSagas =>
        Set<CheckoutSaga>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(OrderDbContext).Assembly);
    }
}