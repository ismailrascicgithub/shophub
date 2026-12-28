using ShopHub.Order.Application.Features.Checkout;
using Microsoft.Extensions.Logging.Abstractions;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Order.Application;
using ShopHub.Order.Domain.Enums;

namespace ShopHub.UnitTests;

public sealed class CheckoutOrchestratorTests
{
    private readonly CheckoutStore store = new();
    private readonly CheckoutOrchestrator orchestrator;

    public CheckoutOrchestratorTests()
    {
        orchestrator = new CheckoutOrchestrator(store, store, store, store, new(), NullLogger<CheckoutOrchestrator>.Instance);
    }

    [Fact]
    public async Task RejectionFollowedByLateReservationReleasesStockWithoutReopeningOrder()
    {
        var id = store.Order.Id;
        await orchestrator.HandleAsync(new StockRejected(id, "Sold out", "original"), default);
        Assert.IsType<OrderCancelled>(Assert.Single(store.Saved));
        store.Saved.Clear();

        await orchestrator.HandleAsync(new StockReserved(id, "retry"), default);
        await orchestrator.HandleAsync(new StockReleased(id, "original"), default);

        Assert.Equal(new ReleaseStock(id, "original"), Assert.Single(store.Saved));
        Assert.Equal(CheckoutSagaState.Cancelled, store.Saga.CurrentState);
        Assert.Equal(OrderStatus.Cancelled, store.Order.Status);
        Assert.Equal("Sold out", store.Order.FailureReason);
    }

    [Fact]
    public async Task FirstReservationStartsPaymentAndDuplicateDoesNotReleaseStock()
    {
        var message = new StockReserved(store.Order.Id, "original");
        await orchestrator.HandleAsync(message, default);
        await orchestrator.HandleAsync(message, default);

        Assert.IsType<ProcessPayment>(Assert.Single(store.Saved));
        Assert.Equal(CheckoutSagaState.AwaitingPayment, store.Saga.CurrentState);
    }

    [Theory]
    [InlineData(CheckoutSagaState.AwaitingStockCommit)]
    [InlineData(CheckoutSagaState.AwaitingStockRelease)]
    [InlineData(CheckoutSagaState.Completed)]
    public async Task DuplicateReservationIsIgnoredInLaterPhases(CheckoutSagaState phase)
    {
        store.Saga.MoveTo(CheckoutSagaState.AwaitingStock, phase);
        await orchestrator.HandleAsync(new StockReserved(store.Order.Id, "original"), default);
        Assert.Empty(store.Saved);
        Assert.Equal(phase, store.Saga.CurrentState);
    }

    [Fact]
    public async Task DuplicateStartReservesStockOnlyOnce()
    {
        store.HasSaga = false;
        var message = new OrderCreated(store.Order.Id, "start");
        await orchestrator.StartAsync(message, default);
        await orchestrator.StartAsync(message, default);

        var reservation = Assert.IsType<ReserveStock>(Assert.Single(store.Saved));
        Assert.Equal(message.OrderId, reservation.OrderId);
        Assert.Equal(message.CorrelationId, reservation.CorrelationId);
        Assert.Equal(1, Assert.Single(reservation.Items).Quantity);
        Assert.Equal(CheckoutSagaState.AwaitingStock, store.Saga.CurrentState);
    }

    [Fact]
    public async Task ConfirmationRequiresStockCommitAndIgnoresRepeatedEvents()
    {
        var id = store.Order.Id;
        await orchestrator.HandleAsync(new StockReserved(id, "original"), default);
        var paid = new PaymentSucceeded(id, Guid.NewGuid(), "tx", "original");
        await orchestrator.HandleAsync(paid, default);
        await orchestrator.HandleAsync(paid, default);
        Assert.Equal(OrderStatus.PaymentSucceeded, store.Order.Status);
        Assert.Equal(CheckoutSagaState.AwaitingStockCommit, store.Saga.CurrentState);

        var committed = new StockCommitted(id, "original");
        await orchestrator.HandleAsync(committed, default);
        await orchestrator.HandleAsync(committed, default);
        Assert.Collection(store.Saved,
            item => Assert.IsType<ProcessPayment>(item),
            item => Assert.Equal(new CommitStock(id, "original"), item),
            item =>
            {
                var confirmation = Assert.IsType<OrderConfirmed>(item);
                Assert.Equal(id, confirmation.OrderId);
                Assert.Equal(Assert.Single(store.Order.Items).BasketItemId, Assert.Single(confirmation.Items).BasketItemId);
            });
        Assert.Equal(OrderStatus.Confirmed, store.Order.Status);
        Assert.Equal(CheckoutSagaState.Completed, store.Saga.CurrentState);
    }

    [Fact]
    public async Task DeclineCancelsOnlyAfterReleaseAndPreservesReason()
    {
        var id = store.Order.Id;
        await orchestrator.HandleAsync(new StockReserved(id, "original"), default);
        store.Saved.Clear();
        var failed = new PaymentFailed(id, Guid.NewGuid(), "Declined", "original");
        await orchestrator.HandleAsync(failed, default);
        await orchestrator.HandleAsync(failed, default);
        Assert.Equal(OrderStatus.Compensating, store.Order.Status);
        Assert.Equal(new ReleaseStock(id, "original"), Assert.Single(store.Saved));
        await orchestrator.HandleAsync(new StockReleased(id, "original"), default);
        Assert.Equal(new OrderCancelled(id, "Declined", "original"), store.Saved.Last());
        Assert.Equal(OrderStatus.Cancelled, store.Order.Status);
    }

    [Fact]
    public async Task UnknownSagaCannotTriggerPayment()
    {
        await Assert.ThrowsAsync<OrderNotFoundException>(() =>
            orchestrator.HandleAsync(new StockReserved(Guid.NewGuid(), "unknown"), default));
        Assert.Empty(store.Saved);
    }
}
