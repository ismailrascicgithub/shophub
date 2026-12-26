using ShopHub.Payment.Application.Features.Payments.Shared;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PaymentEntity = ShopHub.Payment.Domain.Entities.Payment;

namespace ShopHub.Payment.Infrastructure.Persistence;

public sealed class PaymentStore(PaymentDbContext dbContext) : IPaymentStore
{
    public Task<PaymentEntity?> FindAsync(Guid orderId, CancellationToken cancellationToken) =>
        dbContext.Payments.SingleOrDefaultAsync(payment => payment.OrderId == orderId, cancellationToken);

    public Task<PaymentEntity?> FindVisibleAsync(
        Guid orderId, string userId, bool isAdmin, CancellationToken cancellationToken) =>
        dbContext.Payments.AsNoTracking().SingleOrDefaultAsync(
            payment => payment.OrderId == orderId && (isAdmin || payment.UserId == userId), cancellationToken);

    public async Task<(PaymentEntity Payment, bool Created)> InsertOrLoadAsync(
        PaymentEntity payment, bool simulateFailure, CancellationToken cancellationToken)
    {
        dbContext.Payments.Add(payment).Property<bool>("SimulateFailure").CurrentValue = simulateFailure;
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return (payment, true);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            dbContext.ChangeTracker.Clear();
            var existing = await FindAsync(payment.OrderId, cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return (existing, false);
        }
    }

    public bool SimulatesFailure(PaymentEntity payment) =>
        dbContext.Entry(payment).Property<bool>("SimulateFailure").CurrentValue;

    public async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task<bool> TryReloadAsync(PaymentEntity payment, CancellationToken cancellationToken)
    {
        var entry = dbContext.Entry(payment);
        await entry.ReloadAsync(cancellationToken);
        return entry.State != EntityState.Detached;
    }
}
