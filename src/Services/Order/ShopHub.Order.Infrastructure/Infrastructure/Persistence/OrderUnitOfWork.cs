using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShopHub.Order.Application;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;
using Wolverine.EntityFrameworkCore;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Infrastructure.Persistence;

public sealed class OrderUnitOfWork(IDbContextOutbox<OrderDbContext> outbox) : IOrderUnitOfWork
{
    private OrderDbContext Db => outbox.DbContext;

    public void AddOrder(OrderEntity order, PaymentOutcome outcome) =>
        Db.Orders.Add(order).Property<PaymentOutcome>("RequestedPaymentOutcome").CurrentValue = outcome;

    public Task<PaymentOutcome> GetPaymentOutcomeAsync(Guid orderId, CancellationToken cancellationToken) =>
        Db.Orders.Where(o => o.Id == orderId)
            .Select(o => EF.Property<PaymentOutcome>(o, "RequestedPaymentOutcome"))
            .SingleAsync(cancellationToken);

    public void AddSaga(CheckoutSaga saga) => Db.CheckoutSagas.Add(saga);

    public Task<OrderEntity?> LoadOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
        Db.Orders.Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.Id == orderId, cancellationToken);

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

    public Task<OrderEntity> GetOrderSnapshotAsync(Guid orderId, CancellationToken cancellationToken) =>
        Db.Orders.AsNoTracking().Include(order => order.Items)
            .SingleAsync(order => order.Id == orderId, cancellationToken);

    public Task<OrderEntity?> FindByCheckoutIdAsync(
        string userId, Guid checkoutId, CancellationToken cancellationToken) =>
        Db.Orders.AsNoTracking().Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.UserId == userId && order.CheckoutId == checkoutId,
                cancellationToken);

    public Task<Guid?> FindActiveBasketOrderAsync(
        string userId, string basketVersion, CancellationToken cancellationToken) =>
        Db.Orders.Where(order => order.UserId == userId &&
                                 order.BasketVersion == basketVersion &&
                                 order.Status != OrderStatus.Cancelled)
            .Select(order => (Guid?)order.Id)
            .SingleOrDefaultAsync(cancellationToken);

    public async ValueTask PublishAsync<T>(T message) where T : notnull =>
        await outbox.PublishAsync(message);

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new OrderConcurrencyException(exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new OrderWriteConflictException(exception);
        }
    }
}
