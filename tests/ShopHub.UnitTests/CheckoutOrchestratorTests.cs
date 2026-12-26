using Microsoft.Extensions.Logging.Abstractions;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Order.Application;
using ShopHub.Order.Application.Clients;
using ShopHub.Order.Features.Orders.CreateOrder;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Domain.ValueObjects;
using ShopHub.Order.Features.Checkout;
using CustomerOrder = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.UnitTests;

public sealed class CheckoutOrchestratorTests
{
    private readonly CheckoutStore store = new();
    private readonly CheckoutOrchestrator orchestrator;

    public CheckoutOrchestratorTests()
    {
        orchestrator = new CheckoutOrchestrator(store, NullLogger<CheckoutOrchestrator>.Instance);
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

    private CheckoutRetry Recovery() => new(store, new CheckoutRecoveryOptions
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

    [Theory]
    [InlineData(99, 1)]
    [InlineData(101, 1)]
    [InlineData(100, 2)]
    public async Task ChangedQuoteDoesNotStartCheckout(int price, int quantity)
    {
        var clients = new CheckoutClients();
        var handler = new CreateOrderHandler(store, clients, clients, NullLogger<CreateOrderHandler>.Instance);
        var request = new CreateOrderRequest(Guid.NewGuid(),
            new("Demo Customer", "Test Street", "Sarajevo", "71000", "BA", "+38761123456"),
            "Success", [new(clients.ProductId, quantity, price)]);
        await Assert.ThrowsAsync<CheckoutChangedException>(() =>
            handler.HandleAsync("customer", "token", request, "test", default));
        Assert.Empty(store.Saved);
        Assert.Throws<OrderValidationException>(() => CreateOrderValidator.Validate(request with { ExpectedItems = null }));
    }

    private sealed class CheckoutClients : IBasketClient, ICatalogClient
    {
        public Guid ProductId { get; } = Guid.NewGuid();

        public Task<BasketResponse> GetBasketAsync(string authorization, CancellationToken cancellationToken) =>
            Task.FromResult(new BasketResponse([new(ProductId, 1)], "0000000000000001"));

        public Task<IReadOnlyDictionary<Guid, CatalogProductResponse>> GetProductsAsync(
            Guid[] productIds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, CatalogProductResponse>>(
                new Dictionary<Guid, CatalogProductResponse> { [ProductId] = new(ProductId, "Monitor", 100m, true) });
    }

    private sealed class CheckoutStore : IOrderUnitOfWork
    {
        public CustomerOrder Order { get; } = CustomerOrder.Create("customer", Guid.NewGuid(),
            new ShippingAddress("Demo Customer", "Main Street", "Sarajevo", "71000", "BA", "+38761123456"),
            PaymentOutcome.Success, "0000000000000001");
        public CheckoutSaga Saga { get; }
        public List<object> Saved { get; } = [];
        private readonly List<object> pending = [];

        public CheckoutStore()
        {
            Order.AddItem(Guid.NewGuid(), "Monitor", 249.99m, 1);
            Saga = CheckoutSaga.Start(Order.Id, "original");
        }

        public Task<CustomerOrder?> LoadOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
            Task.FromResult(orderId == Order.Id ? Order : null);

        public Task<CheckoutSaga?> LoadSagaAsync(Guid orderId, CancellationToken cancellationToken,
            DateTimeOffset? cutoff = null) => Task.FromResult(orderId == Saga.OrderId ? Saga : null);

        public ValueTask PublishAsync<T>(T message) where T : notnull
        {
            pending.Add(message);
            return ValueTask.CompletedTask;
        }

        public Task SaveAsync(CancellationToken cancellationToken)
        {
            Saved.AddRange(pending);
            pending.Clear();
            return Task.CompletedTask;
        }

        public void AddOrder(CustomerOrder order) => throw new NotSupportedException();
        public void AddSaga(CheckoutSaga saga) => throw new NotSupportedException();
        public Task<CustomerOrder> GetOrderSnapshotAsync(Guid orderId, CancellationToken cancellationToken) =>
            Task.FromResult(Order);
        public Task<CustomerOrder?> FindByCheckoutIdAsync(string userId, Guid checkoutId,
            CancellationToken cancellationToken) => Task.FromResult<CustomerOrder?>(null);
        public Task<Guid?> FindActiveBasketOrderAsync(string userId, string basketVersion,
            CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
