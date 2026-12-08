using Microsoft.Extensions.Logging;
using ShopHub.Order.Application;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;

namespace ShopHub.Order.Features.Checkout;

public sealed class CheckoutRetry(
    IOrderUnitOfWork unitOfWork,
    CheckoutRecoveryOptions options,
    ILogger<CheckoutRetry> logger)
{
    public async Task<bool> TrySendAsync(
        Guid orderId,
        string? administratorId,
        CancellationToken cancellationToken,
        CheckoutSagaState? expectedPhase = null)
    {
        var now = DateTimeOffset.UtcNow;
        var cutoff = now - options.RetryDelay;
        var saga = await unitOfWork.LoadSagaAsync(orderId, cancellationToken, cutoff);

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

        var order = await unitOfWork.GetOrderSnapshotAsync(orderId, cancellationToken);
        var correlationId = saga.CorrelationId;
        string operation;
        switch (saga.CurrentState)
        {
            case CheckoutSagaState.AwaitingStock when order.Status == OrderStatus.Pending:
                await unitOfWork.PublishAsync(new ReserveStock(orderId, CheckoutOrchestrator.GetItems(order), correlationId));
                operation = "stock reservation";
                break;
            case CheckoutSagaState.AwaitingStockCommit when order.Status == OrderStatus.PaymentSucceeded:
                await unitOfWork.PublishAsync(new CommitStock(orderId, correlationId));
                operation = "stock confirmation";
                break;
            case CheckoutSagaState.AwaitingStockRelease when order.Status == OrderStatus.Compensating:
                await unitOfWork.PublishAsync(new ReleaseStock(orderId, correlationId));
                operation = "stock release";
                break;
            case CheckoutSagaState.AwaitingPayment when order.Status == OrderStatus.PaymentProcessing:
                await unitOfWork.PublishAsync(new ProcessPayment(orderId, order.UserId,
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
            await unitOfWork.SaveAsync(cancellationToken);
        }
        catch (OrderConcurrencyException)
        {
            return false;
        }

        logger.LogWarning(
            "Retried {Operation} for order {OrderId} with correlation {CorrelationId}. Automatic attempts: {AttemptCount}. Administrator: {AdministratorId}",
            operation, orderId, saga.CorrelationId, saga.AutomaticRecoveryAttempts, administratorId);
        return true;
    }
}
