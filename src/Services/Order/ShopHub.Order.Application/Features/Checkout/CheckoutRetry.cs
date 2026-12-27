using Microsoft.Extensions.Logging;
using ShopHub.Order.Application;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;

namespace ShopHub.Order.Application.Features.Checkout;

public sealed class CheckoutRetry(
    IOrderRepository orders,
    ICheckoutSagaRepository sagas,
    IIntegrationEventPublisher publisher,
    IUnitOfWork unitOfWork,
    CheckoutRecoveryOptions options,
    ILogger<CheckoutRetry> logger)
{
    public async Task<bool> TrySendAsync(
        Guid orderId,
        string? administratorId,
        CancellationToken cancellationToken,
        CheckoutSagaState? expectedPhase = null,
        bool cancel = false)
    {
        var now = DateTimeOffset.UtcNow;
        var cutoff = now - options.RetryDelay;
        var saga = await sagas.LoadSagaAsync(orderId, cancellationToken, cutoff);

        if (saga is null || !CheckoutSaga.SupportsRecovery(saga.CurrentState) ||
            (expectedPhase.HasValue && expectedPhase.Value != saga.CurrentState))
        {
            return false;
        }

        var automatic = administratorId is null;
        var needsReview = saga.NeedsRecoveryReview(options.MaxAutomaticAttempts, cutoff);
        if (automatic ? needsReview : !needsReview)
        {
            return false;
        }

        if (cancel && (automatic || saga.CurrentState == CheckoutSagaState.AwaitingStockCommit))
            return false;

        if (cancel && saga.CurrentState == CheckoutSagaState.AwaitingStock)
        {
            var pending = await orders.LoadOrderAsync(orderId, cancellationToken);
            if (pending is null || pending.Status != OrderStatus.Pending)
                return false;

            const string reason = "Cancelled by administrator before payment.";
            pending.CancelBeforeReservation(reason);
            saga.MoveTo(CheckoutSagaState.AwaitingStock, CheckoutSagaState.Cancelled);
            await publisher.PublishAsync(new ReleaseStock(orderId, saga.CorrelationId, IfReserved: true));
            await publisher.PublishAsync(new OrderCancelled(orderId, reason, saga.CorrelationId));
            return await SaveAsync(cancellationToken);
        }

        var order = await orders.GetOrderSnapshotAsync(orderId, cancellationToken);
        var correlationId = saga.CorrelationId;
        string operation;
        switch (saga.CurrentState)
        {
            case CheckoutSagaState.AwaitingStock when order.Status == OrderStatus.Pending:
                await publisher.PublishAsync(new ReserveStock(orderId, CheckoutOrchestrator.GetItems(order), correlationId));
                operation = "stock reservation";
                break;
            case CheckoutSagaState.AwaitingStockCommit when order.Status == OrderStatus.PaymentSucceeded:
                await publisher.PublishAsync(new CommitStock(orderId, correlationId));
                operation = "stock confirmation";
                break;
            case CheckoutSagaState.AwaitingStockRelease when order.Status == OrderStatus.Compensating:
                await publisher.PublishAsync(new ReleaseStock(orderId, correlationId));
                operation = "stock release";
                break;
            case CheckoutSagaState.AwaitingPayment when order.Status == OrderStatus.PaymentProcessing:
                if (cancel)
                    saga.RequestPaymentCancellation();
                await publisher.PublishAsync(new ProcessPayment(orderId, order.UserId,
                    order.TotalAmount, order.Currency,
                    await orders.GetPaymentOutcomeAsync(orderId, cancellationToken) == PaymentOutcome.Failure, correlationId,
                    saga.PaymentCancellationRequested,
                    options.ChargeBefore(now, saga.AutomaticRecoveryAttempts + (automatic ? 1 : 0))));
                operation = saga.PaymentCancellationRequested ? "payment cancellation" : "payment reconciliation";
                break;
            default:
                return false;
        }

        saga.RecordCheckoutRetry(now, automatic);
        if (!await SaveAsync(cancellationToken))
            return false;

        logger.LogWarning(
            "Retried {Operation} for order {OrderId} with correlation {CorrelationId}. Automatic attempts: {AttemptCount}. Administrator: {AdministratorId}",
            operation, orderId, saga.CorrelationId, saga.AutomaticRecoveryAttempts, administratorId);
        return true;
    }

    private async Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveAsync(cancellationToken);
            return true;
        }
        catch (OrderConcurrencyException)
        {
            return false;
        }
    }
}
