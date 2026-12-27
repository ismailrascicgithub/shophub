using ShopHub.Order.Application.Features.Checkout;
using Microsoft.Extensions.Logging.Abstractions;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Order.Application;
using ShopHub.Order.Domain.Enums;

namespace ShopHub.UnitTests;

public sealed class CheckoutRetryTests
{
    private readonly CheckoutStore store = new();
    private readonly CheckoutOrchestrator orchestrator;

    public CheckoutRetryTests()
    {
        orchestrator = new CheckoutOrchestrator(store, store, store, store, new(), NullLogger<CheckoutOrchestrator>.Instance);
    }

    private CheckoutRetry Recovery() => new(store, store, store, store, new CheckoutRecoveryOptions
    {
        MaxAutomaticAttempts = 1, RetryDelay = TimeSpan.Zero
    }, NullLogger<CheckoutRetry>.Instance);

    [Fact]
    public async Task OnlyReviewableReservationCanBeCancelledAndLateStockIsReleased()
    {
        var id = store.Order.Id;
        var retry = Recovery();
        Assert.False(await retry.TrySendAsync(id, "admin", default, store.Saga.CurrentState, cancel: true));
        store.Saga.RecordCheckoutRetry(DateTimeOffset.UtcNow.AddMinutes(-1), true);
        Assert.False(await retry.TrySendAsync(id, "admin", default, CheckoutSagaState.AwaitingPayment, cancel: true));
        Assert.True(await retry.TrySendAsync(id, "admin", default, store.Saga.CurrentState, cancel: true));
        Assert.Equal(OrderStatus.Cancelled, store.Order.Status);
        Assert.Contains(new ReleaseStock(id, "original", true), store.Saved);
        await orchestrator.HandleAsync(new StockReserved(id, "original"), default);
        Assert.Contains(new ReleaseStock(id, "original"), store.Saved);
        Assert.False(await retry.TrySendAsync(id, "admin", default, store.Saga.CurrentState, cancel: true));
    }

    [Fact]
    public async Task PaymentCancellationPersistsAcrossRetriesAndCannotCancelPaidOrder()
    {
        var id = store.Order.Id;
        var retry = Recovery();
        await orchestrator.HandleAsync(new StockReserved(id, "original"), default);
        store.Saved.Clear();
        store.Saga.RecordCheckoutRetry(DateTimeOffset.UtcNow.AddMinutes(-1), true);
        Assert.True(await retry.TrySendAsync(id, "admin", default, store.Saga.CurrentState, cancel: true));
        Assert.True(await retry.TrySendAsync(id, "admin", default, store.Saga.CurrentState));
        Assert.Equal(2, store.Saved.Count);
        Assert.All(store.Saved, item => Assert.True(Assert.IsType<ProcessPayment>(item).CancelRequested));
        Assert.Equal(OrderStatus.PaymentProcessing, store.Order.Status);

        await orchestrator.HandleAsync(new PaymentSucceeded(id, Guid.NewGuid(), "paid", "original"), default);
        store.Saga.RecordCheckoutRetry(DateTimeOffset.UtcNow.AddMinutes(-1), true);
        Assert.False(await retry.TrySendAsync(id, "admin", default, store.Saga.CurrentState, cancel: true));
        Assert.Equal(OrderStatus.PaymentSucceeded, store.Order.Status);
    }

    [Fact]
    public async Task PaymentRetryUsesOriginalSimulationChoice()
    {
        store.Outcome = PaymentOutcome.Failure;
        var id = store.Order.Id;
        await orchestrator.HandleAsync(new StockReserved(id, "original"), default);
        Assert.True(await Recovery().TrySendAsync(id, null, default));
        Assert.Equal(2, store.Saved.Count);
        Assert.All(store.Saved, message => Assert.True(Assert.IsType<ProcessPayment>(message).SimulateFailure));
    }

    [Fact]
    public async Task ReviewExpiresAllAutomaticPermissionsAndAdminGetsOneWindow()
    {
        var options = new CheckoutRecoveryOptions();
        var id = store.Order.Id;
        await orchestrator.HandleAsync(new StockReserved(id, "original"), default);
        var start = store.Saga.UpdatedAt;
        var review = start + options.RetryDelay * (options.MaxAutomaticAttempts + 1);
        Assert.True(Assert.IsType<ProcessPayment>(Assert.Single(store.Saved)).ChargeBefore <= review);
        for (var i = 1; i <= options.MaxAutomaticAttempts; i++)
        {
            var issued = start + options.RetryDelay * i;
            Assert.Equal(review, options.ChargeBefore(issued, i));
            store.Saga.RecordCheckoutRetry(issued.AddMinutes(-2), true);
        }

        var retry = new CheckoutRetry(store, store, store, store, options, NullLogger<CheckoutRetry>.Instance);
        Assert.False(await retry.TrySendAsync(id, null, default));
        Assert.True(await retry.TrySendAsync(id, "admin", default, CheckoutSagaState.AwaitingPayment));
        var manual = Assert.IsType<ProcessPayment>(store.Saved.Last());
        Assert.Equal(store.Saga.LastRecoveryAttemptAt + options.RetryDelay, manual.ChargeBefore);
        Assert.False(await retry.TrySendAsync(id, "admin", default, CheckoutSagaState.AwaitingPayment));
    }

    [Fact]
    public async Task AutomaticRetryStopsAtLimitUntilAdminIntervenes()
    {
        var retry = Recovery();
        var id = store.Order.Id;
        Assert.True(await retry.TrySendAsync(id, null, default));
        Assert.False(await retry.TrySendAsync(id, null, default));
        Assert.True(await retry.TrySendAsync(id, "admin", default, CheckoutSagaState.AwaitingStock));
        Assert.Equal(1, store.Saga.AutomaticRecoveryAttempts);
        Assert.Equal(2, store.Saved.Count);
        Assert.All(store.Saved, item => Assert.Equal(id, Assert.IsType<ReserveStock>(item).OrderId));
    }

    [Fact]
    public async Task CooldownBlocksPrematureRetry()
    {
        var retry = new CheckoutRetry(store, store, store, store, new CheckoutRecoveryOptions
        {
            RetryDelay = TimeSpan.FromMinutes(10)
        }, NullLogger<CheckoutRetry>.Instance);
        Assert.False(await retry.TrySendAsync(store.Order.Id, null, default));
        Assert.Empty(store.Saved);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RetryResendsOnlyOutstandingInventoryOperation(bool paid)
    {
        var id = store.Order.Id;
        await orchestrator.HandleAsync(new StockReserved(id, "original"), default);
        if (paid)
            await orchestrator.HandleAsync(new PaymentSucceeded(id, Guid.NewGuid(), "tx", "original"), default);
        else
            await orchestrator.HandleAsync(new PaymentFailed(id, Guid.NewGuid(), "declined", "original"), default);

        store.Saved.Clear();
        Assert.True(await Recovery().TrySendAsync(id, null, default));
        if (paid)
            Assert.Equal(new CommitStock(id, "original"), Assert.Single(store.Saved));
        else
            Assert.Equal(new ReleaseStock(id, "original"), Assert.Single(store.Saved));
    }

    [Fact]
    public async Task ConcurrencyConflictDoesNotFlushRetry()
    {
        var conflicting = new CheckoutStore { SaveFailure = new OrderConcurrencyException(new Exception()) };
        var retry = new CheckoutRetry(conflicting, conflicting, conflicting, conflicting, new CheckoutRecoveryOptions { RetryDelay = TimeSpan.Zero },
            NullLogger<CheckoutRetry>.Instance);
        Assert.False(await retry.TrySendAsync(conflicting.Order.Id, null, default));
        Assert.Empty(conflicting.Saved);
    }
}
