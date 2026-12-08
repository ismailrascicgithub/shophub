using Microsoft.EntityFrameworkCore;
using ShopHub.Common.Exceptions;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Infrastructure.Persistence;
using Wolverine.EntityFrameworkCore;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Features.Checkout;

public sealed class CheckoutOrchestrator(
    IDbContextOutbox<OrderDbContext> outbox,
    ILogger<CheckoutOrchestrator> logger)
{
    private OrderDbContext Db => outbox.DbContext;

    public async Task StartAsync(
        OrderCreated message,
        CancellationToken cancellationToken)
    {
        var order = await LoadOrderAsync(
            message.OrderId,
            cancellationToken);

        var existingSaga = await Db.CheckoutSagas
            .SingleOrDefaultAsync(
                saga => saga.OrderId == message.OrderId,
                cancellationToken);

        if (existingSaga is not null)
        {
            return;
        }

        order.EnsureReadyForCheckout();

        var saga = CheckoutSaga.Start(
            order.Id,
            message.CorrelationId);

        Db.CheckoutSagas.Add(saga);

        await outbox.PublishAsync(
            new ReserveStock(
                order.Id,
                GetItems(order),
                saga.CorrelationId));

        await outbox.SaveChangesAndFlushMessagesAsync(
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

                await outbox.PublishAsync(
                    new ProcessPayment(
                        order.Id,
                        order.UserId,
                        order.TotalAmount,
                        order.Currency,
                        order.RequestedPaymentOutcome ==
                            PaymentOutcome.Failure,
                        saga.CorrelationId));
            },
            cancellationToken);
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

                await outbox.PublishAsync(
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

                await outbox.PublishAsync(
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

                await outbox.PublishAsync(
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

                await outbox.PublishAsync(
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

                await outbox.PublishAsync(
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
        CancellationToken cancellationToken)
    {
        var saga = await Db.CheckoutSagas
            .SingleOrDefaultAsync(
                value => value.OrderId == orderId,
                cancellationToken)
            ?? throw new NotFoundException(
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

        await outbox.SaveChangesAndFlushMessagesAsync(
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
        return await Db.Orders
            .Include(order => order.Items)
            .SingleOrDefaultAsync(
                order => order.Id == orderId,
                cancellationToken)
            ?? throw new NotFoundException(
                "Order",
                orderId);
    }

    internal static CheckoutItem[] GetItems(
        OrderEntity order)
    {
        return order.Items
            .Select(item => new CheckoutItem(
                item.ProductId,
                item.Quantity))
            .ToArray();
    }
}
