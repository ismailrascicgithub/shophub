using Microsoft.EntityFrameworkCore;
using PaymentEntity = ShopHub.Payment.Domain.Entities.Payment;

namespace ShopHub.Payment.Infrastructure.Persistence;

public sealed class PaymentDbContext(
    DbContextOptions<PaymentDbContext> options)
    : DbContext(options)
{
    public DbSet<PaymentEntity> Payments =>
        Set<PaymentEntity>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Payments.SimulatedProviderTransaction>(entity =>
        {
            entity.ToTable("SimulatedProviderTransactions");
            entity.HasKey(row => row.PaymentId);
            entity.Property(row => row.PaymentId).ValueGeneratedNever();
            entity.Property(row => row.TransactionReference).HasMaxLength(100);
            entity.Property(row => row.FailureReason).HasMaxLength(500);
        });

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(PaymentDbContext).Assembly);
    }
}
