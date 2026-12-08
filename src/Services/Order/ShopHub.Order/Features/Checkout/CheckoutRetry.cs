using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Infrastructure.Persistence;
using Wolverine.EntityFrameworkCore;

namespace ShopHub.Order.Features.Checkout;

public sealed class CheckoutRetry(
    IDbContextOutbox<OrderDbContext> outbox,
    IOptions<CheckoutRecoveryOptions> options,
    ILogger<CheckoutRetry> logger)
{
    public async Task<bool> TrySendAsync(
        Guid orderId,
        string? administratorId,
        CancellationToken cancellationToken,
        CheckoutSagaState? expectedPhase = null)
    {
        var db = outbox.DbContext;
        var now = DateTimeOffset.UtcNow;
        var cutoff = now - options.Value.RetryDelay;
        var saga = await db.CheckoutSagas.SingleOrDefaultAsync(
            saga => saga.OrderId == orderId &&
                    (saga.LastRecoveryAttemptAt ?? saga.UpdatedAt) <= cutoff,
            cancellationToken);

        if (saga is null || !CheckoutSaga.SupportsRecovery(saga.CurrentState) ||
            (expectedPhase.HasValue && expectedPhase.Value != saga.CurrentState))
        {
            return false;
        }

        var automatic = administratorId is null;
        var needsReview = saga.NeedsRecoveryReview(options.Value.MaxAutomaticAttempts, cutoff);
        if (automatic ? needsReview : !needsReview)
        {
            return false;
        }

        var order = await db.Orders.AsNoTracking()
            .Include(order => order.Items)
            .SingleAsync(order => order.Id == orderId, cancellationToken);
        var correlationId = saga.CorrelationId;
        string operation;
        switch (saga.CurrentState)
        {
            case CheckoutSagaState.AwaitingStock when order.Status == OrderStatus.Pending:
                await outbox.PublishAsync(new ReserveStock(orderId, CheckoutOrchestrator.GetItems(order), correlationId));
                operation = "stock reservation";
                break;
            case CheckoutSagaState.AwaitingStockCommit when order.Status == OrderStatus.PaymentSucceeded:
                await outbox.PublishAsync(new CommitStock(orderId, correlationId));
                operation = "stock confirmation";
                break;
            case CheckoutSagaState.AwaitingStockRelease when order.Status == OrderStatus.Compensating:
                await outbox.PublishAsync(new ReleaseStock(orderId, correlationId));
                operation = "stock release";
                break;
            case CheckoutSagaState.AwaitingPayment when order.Status == OrderStatus.PaymentProcessing:
                await outbox.PublishAsync(new ProcessPayment(orderId, order.UserId,
                    order.TotalAmount, order.Currency,
                    order.RequestedPaymentOutcome == PaymentOutcome.Failure, correlationId));
                operation = "payment reconciliation";
                break;
            default:
                return false;
        }

        saga.RecordCheckoutRetry(now, automatic);
        try
        {
            await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }

        logger.LogWarning(
            "Retried {Operation} for order {OrderId} with correlation {CorrelationId}. Automatic attempts: {AttemptCount}. Administrator: {AdministratorId}",
            operation, orderId, saga.CorrelationId, saga.AutomaticRecoveryAttempts, administratorId);
        return true;
    }
}
