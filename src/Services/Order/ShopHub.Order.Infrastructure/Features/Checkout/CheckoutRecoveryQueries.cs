using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Infrastructure.Persistence;

namespace ShopHub.Order.Infrastructure.Features.Checkout;

public static class CheckoutRecoveryQueries
{
    public static IQueryable<CheckoutSaga> StalledCheckouts(this OrderDbContext db, DateTimeOffset cutoff)
    {
        return db.CheckoutSagas.Where(saga =>
            (saga.LastRecoveryAttemptAt ?? saga.UpdatedAt) <= cutoff &&
            db.Orders.Any(order => order.Id == saga.OrderId &&
                ((saga.CurrentState == CheckoutSagaState.AwaitingStock &&
                  order.Status == OrderStatus.Pending) ||
                 (saga.CurrentState == CheckoutSagaState.AwaitingPayment &&
                  order.Status == OrderStatus.PaymentProcessing) ||
                 (saga.CurrentState == CheckoutSagaState.AwaitingStockCommit &&
                  order.Status == OrderStatus.PaymentSucceeded) ||
                 (saga.CurrentState == CheckoutSagaState.AwaitingStockRelease &&
                  order.Status == OrderStatus.Compensating))));
    }
}
