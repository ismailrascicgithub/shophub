using Microsoft.Extensions.Logging;
using ShopHub.Order.Application;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Application.Features.Checkout;

public sealed class CheckoutOrchestrator(
    IOrderRepository orders,
    ICheckoutSagaRepository sagas,
    IIntegrationEventPublisher publisher,
    IUnitOfWork unitOfWork,
    CheckoutRecoveryOptions options,
    ILogger<CheckoutOrchestrator> logger)
{
    public async Task StartAsync(
        OrderCreated message,
        CancellationToken cancellationToken)
    {
        var order = await LoadOrderAsync(
            message.OrderId,
            cancellationToken);

        var existingSaga = await sagas.LoadSagaAsync(message.OrderId, cancellationToken);

        if (existingSaga is not null)
        {
            return;
        }

        order.EnsureReadyForCheckout();

        var saga = CheckoutSaga.Start(
            order.Id,
            message.CorrelationId);

        sagas.AddSaga(saga);

        await publisher.PublishAsync(
            new ReserveStock(
                order.Id,
                GetItems(order),
                saga.CorrelationId));

        await unitOfWork.SaveAsync(
            cancellationToken);

        logger.LogInformation(
            "Checkout saga started for order {OrderId}",
            order.Id);
    }

    public Task HandleAsync(
        StockReserved message,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            message.OrderId,
            CheckoutSagaState.AwaitingStock,
            CheckoutSagaState.AwaitingPayment,
            async (order, saga) =>
            {
                order.MarkStockReserved();
                order.MarkPaymentProcessing();

                await publisher.PublishAsync(
                    new ProcessPayment(
                        order.Id,
                        order.UserId,
                        order.TotalAmount,
                        order.Currency,
                        await orders.GetPaymentOutcomeAsync(order.Id, cancellationToken) == PaymentOutcome.Failure,
                        saga.CorrelationId,
                        ChargeBefore: options.ChargeBefore(DateTimeOffset.UtcNow, 0)));
            },
            cancellationToken,
            onCancelled: ReleaseLateReservationAsync);
    }

    private async Task ReleaseLateReservationAsync(CheckoutSaga saga, CancellationToken cancellationToken)
    {
        await publisher.PublishAsync(new ReleaseStock(saga.OrderId, saga.CorrelationId));
        await unitOfWork.SaveAsync(cancellationToken);

        logger.LogInformation("Requested release of a late reservation for cancelled order {OrderId}",
            saga.OrderId);
    }

    public Task HandleAsync(
        StockRejected message,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            message.OrderId,
            CheckoutSagaState.AwaitingStock,
            CheckoutSagaState.Cancelled,
            async (order, saga) =>
            {
                order.MarkStockRejected(message.Reason);
                order.MarkCancelled();

                await publisher.PublishAsync(
                    new OrderCancelled(
                        order.Id,
                        message.Reason,
                        saga.CorrelationId));
            },
            cancellationToken);
    }

    public Task HandleAsync(
        PaymentSucceeded message,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            message.OrderId,
            CheckoutSagaState.AwaitingPayment,
            CheckoutSagaState.AwaitingStockCommit,
            async (order, saga) =>
            {
                order.MarkPaymentSucceeded();

                await publisher.PublishAsync(
                    new CommitStock(
                        order.Id,
                        saga.CorrelationId));
            },
            cancellationToken);
    }

    public Task HandleAsync(
        PaymentFailed message,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            message.OrderId,
            CheckoutSagaState.AwaitingPayment,
            CheckoutSagaState.AwaitingStockRelease,
            async (order, saga) =>
            {
                order.MarkPaymentFailed(message.Reason);
                order.MarkCompensating();

                await publisher.PublishAsync(
                    new ReleaseStock(
                        order.Id,
                        saga.CorrelationId));
            },
            cancellationToken);
    }

    public Task HandleAsync(
        StockCommitted message,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            message.OrderId,
            CheckoutSagaState.AwaitingStockCommit,
            CheckoutSagaState.Completed,
            async (order, saga) =>
            {
                order.MarkConfirmed();

                await publisher.PublishAsync(
                    new OrderConfirmed(
                        order.Id,
                        order.UserId,
                        GetItems(order),
                        saga.CorrelationId));
            },
            cancellationToken);
    }

    public Task HandleAsync(
        StockReleased message,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            message.OrderId,
            CheckoutSagaState.AwaitingStockRelease,
            CheckoutSagaState.Cancelled,
            async (order, saga) =>
            {
                order.MarkCancelled();

                await publisher.PublishAsync(
                    new OrderCancelled(
                        order.Id,
                        order.FailureReason
                            ?? "Checkout was cancelled.",
                        saga.CorrelationId));
            },
            cancellationToken);
    }

    private async Task TransitionAsync(
        Guid orderId,
        CheckoutSagaState expectedState,
        CheckoutSagaState nextState,
        Func<OrderEntity, CheckoutSaga, Task> operation,
        CancellationToken cancellationToken,
        Func<CheckoutSaga, CancellationToken, Task>? onCancelled = null)
    {
        var saga = await sagas.LoadSagaAsync(orderId, cancellationToken)
            ?? throw new OrderNotFoundException(
                "Checkout saga",
                orderId);

        using var scope = logger.BeginScope(
            new Dictionary<string, object>
            {
                ["OrderId"] = orderId,
                ["CorrelationId"] = saga.CorrelationId
            });

        if (!saga.IsInState(expectedState))
        {
            if (onCancelled is not null && saga.IsInState(CheckoutSagaState.Cancelled))
            {
                await onCancelled(saga, cancellationToken);
                return;
            }

            logger.LogWarning(
                "Ignoring message for saga in state {CurrentState}; " +
                "expected {ExpectedState}",
                saga.CurrentState,
                expectedState);

            return;
        }

        var order = await LoadOrderAsync(
            orderId,
            cancellationToken);

        await operation(order, saga);

        saga.MoveTo(
            expectedState,
            nextState);

        await unitOfWork.SaveAsync(
            cancellationToken);

        logger.LogInformation(
            "Checkout transitioned from {PreviousState} " +
            "to {CurrentState}",
            expectedState,
            nextState);
    }

    private async Task<OrderEntity> LoadOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        return await orders.LoadOrderAsync(orderId, cancellationToken)
            ?? throw new OrderNotFoundException(
                "Order",
                orderId);
    }

    internal static CheckoutItem[] GetItems(
        OrderEntity order)
    {
        return order.Items
            .Select(item => new CheckoutItem(
                item.ProductId,
                item.Quantity,
                item.BasketItemId))
            .ToArray();
    }
}
