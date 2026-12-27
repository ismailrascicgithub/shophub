using Microsoft.EntityFrameworkCore;
using ShopHub.Order.Application;
using ShopHub.Order.Domain.Entities;

namespace ShopHub.Order.Infrastructure.Persistence;

public sealed class CheckoutSagaRepository(OrderSession session) : ICheckoutSagaRepository
{
    private OrderDbContext Db => session.Outbox.DbContext;

    public void AddSaga(CheckoutSaga saga) => Db.CheckoutSagas.Add(saga);

    public Task<CheckoutSaga?> LoadSagaAsync(
        Guid orderId, CancellationToken cancellationToken, DateTimeOffset? cutoff = null)
    {
        var query = Db.CheckoutSagas.Where(saga => saga.OrderId == orderId);
        if (cutoff is { } dueBefore)
        {
            query = query.Where(saga => (saga.LastRecoveryAttemptAt ?? saga.UpdatedAt) <= dueBefore);
        }

        return query.SingleOrDefaultAsync(cancellationToken);
    }
}
