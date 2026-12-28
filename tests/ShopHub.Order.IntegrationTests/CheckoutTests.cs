using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Order.Application;
using ShopHub.Order.Application.Clients;
using ShopHub.Order.Application.Features.Checkout;
using ShopHub.Order.Application.Features.Orders.CreateOrder;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Infrastructure.Persistence;

namespace ShopHub.Order.IntegrationTests;

public sealed class CheckoutTests(CheckoutHost host) : IClassFixture<CheckoutHost>, IAsyncLifetime
{
    private readonly string user = Guid.NewGuid().ToString("N");
    private readonly CheckoutClients clients = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        await db.Orders.Where(x => x.UserId == user).ExecuteDeleteAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConcurrentCheckoutsCommitOneOrderAndPublishOneCreation(bool sameCheckout)
    {
        clients.SynchronizeRequests = true;
        var checkout = Guid.NewGuid();
        var results = await Task.WhenAll(Attempt(checkout), Attempt(sameCheckout ? checkout : Guid.NewGuid()));
        var created = await Next<OrderCreated>();
        Assert.All(results, result => Assert.Equal(created.OrderId, result.Id));
        Assert.Equal(sameCheckout ? 0 : 1, results.Count(x => x.Conflict));

        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var order = await db.Orders.Include(x => x.Items).SingleAsync(x => x.UserId == user);
        Assert.Equal(created.OrderId, order.Id);
        Assert.Equal(clients.Line, Assert.Single(order.Items).BasketItemId);

        // A subsequent publication should not be preceded by a rolled-back OrderCreated.
        await Deliver(x => x.StartAsync(created, default));
        Assert.Equal(order.Id, (await Next<ReserveStock>()).OrderId);

        async Task<(Guid Id, bool Conflict)> Attempt(Guid id)
        {
            try { return (await Place(id), false); }
            catch (BasketAlreadyOrderedException conflict) { return (conflict.OrderId, true); }
        }
    }

    [Fact]
    public async Task ReplayedPaymentAndCommitConfirmOriginalLineOnce()
    {
        var id = await AwaitPayment();
        var paid = new PaymentSucceeded(id, Guid.NewGuid(), "txn", user);
        await Deliver(x => x.HandleAsync(paid, default));
        await Deliver(x => x.HandleAsync(paid, default));
        Assert.Equal(id, (await Next<CommitStock>()).OrderId);
        var committed = new StockCommitted(id, user);
        await Deliver(x => x.HandleAsync(committed, default));
        var beforeReplay = await Versions(id);
        await Deliver(x => x.HandleAsync(committed, default));
        Assert.Equal(beforeReplay, await Versions(id));
        var confirmation = await Next<OrderConfirmed>();
        Assert.Equal(id, confirmation.OrderId);
        Assert.Equal(clients.Line, Assert.Single(confirmation.Items).BasketItemId);
        await VerifyState(id, OrderStatus.Confirmed, CheckoutSagaState.Completed);
    }

    [Fact]
    public async Task LosingPaymentTransitionRollsBackReleaseAndPreservesWinningState()
    {
        var id = await AwaitPayment();
        await using (var stale = host.Services.CreateAsyncScope())
        {
            // Two handlers read the same saga before the successful payment commits.
            var services = stale.ServiceProvider;
            await services.GetRequiredService<IOrderRepository>().LoadOrderAsync(id, default);
            await services.GetRequiredService<ICheckoutSagaRepository>().LoadSagaAsync(id, default);
            var paid = new PaymentSucceeded(id, Guid.NewGuid(), "txn", user);
            await Deliver(x => x.HandleAsync(paid, default));
            Assert.Equal(id, (await Next<CommitStock>()).OrderId);

            var declined = new PaymentFailed(id, Guid.NewGuid(), "Declined", user);
            var handler = services.GetRequiredService<CheckoutOrchestrator>();
            await Assert.ThrowsAsync<OrderConcurrencyException>(() => handler.HandleAsync(declined, default));
        }

        await VerifyState(id, OrderStatus.PaymentSucceeded, CheckoutSagaState.AwaitingStockCommit);
        await Deliver(x => x.HandleAsync(new StockCommitted(id, user), default));
        Assert.Equal(id, (await Next<OrderConfirmed>()).OrderId);
        await VerifyState(id, OrderStatus.Confirmed, CheckoutSagaState.Completed);
    }

    [Fact]
    public async Task FailedPaymentRequiresReleaseBeforeCancellation()
    {
        var id = await AwaitPayment();
        var failed = new PaymentFailed(id, Guid.NewGuid(), "Declined", user);
        await Deliver(x => x.HandleAsync(failed, default));
        await Deliver(x => x.HandleAsync(failed, default));
        Assert.Equal(id, (await Next<ReleaseStock>()).OrderId);
        await VerifyState(id, OrderStatus.Compensating, CheckoutSagaState.AwaitingStockRelease);
        await Deliver(x => x.HandleAsync(new StockReleased(id, user), default));
        Assert.Equal(id, (await Next<OrderCancelled>()).OrderId);
        await VerifyState(id, OrderStatus.Cancelled, CheckoutSagaState.Cancelled);
    }

    [Fact]
    public async Task RetryResumesPersistedPaymentAndRejectsStalePhase()
    {
        var id = await AwaitPayment();
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
            var overdue = DateTimeOffset.UtcNow.AddMinutes(-1);
            await db.CheckoutSagas.Where(x => x.OrderId == id).ExecuteUpdateAsync(
                setters => setters.SetProperty(x => x.UpdatedAt, overdue));
        }
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var retry = scope.ServiceProvider.GetRequiredService<CheckoutRetry>();
            Assert.False(await retry.TrySendAsync(id, null, default, CheckoutSagaState.AwaitingStock));
            Assert.True(await retry.TrySendAsync(id, null, default, CheckoutSagaState.AwaitingPayment));
        }
        Assert.Equal(id, (await Next<ProcessPayment>()).OrderId);
        await VerifyState(id, OrderStatus.PaymentProcessing, CheckoutSagaState.AwaitingPayment, 1);
    }

    private async Task<Guid> AwaitPayment()
    {
        var id = await Place(Guid.NewGuid());
        var created = await Next<OrderCreated>();
        Assert.Equal(id, created.OrderId);
        await Deliver(x => x.StartAsync(created, default));
        await Deliver(x => x.StartAsync(created, default));
        Assert.Equal(id, (await Next<ReserveStock>()).OrderId);
        await Deliver(x => x.HandleAsync(new StockReserved(id, user), default));
        Assert.Equal(id, (await Next<ProcessPayment>()).OrderId);
        return id;
    }

    [Fact]
    public async Task InsufficientStockRejectsCheckoutBeforeOrderCreation()
    {
        using var http = new HttpClient(new InsufficientStockHandler()) { BaseAddress = new Uri("http://basket/") };
        var basket = new Infrastructure.Clients.BasketClient(http,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Infrastructure.Clients.BasketClient>.Instance);
        await Assert.ThrowsAsync<Domain.OrderRuleException>(() => Place(Guid.NewGuid(), basket));

        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        Assert.False(await db.Orders.AnyAsync(x => x.UserId == user));
    }

    private sealed class InsufficientStockHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal("/api/basket/checkout", request.RequestUri?.AbsolutePath);
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.UnprocessableEntity));
        }
    }

    private async Task<Guid> Place(Guid checkout, IBasketClient? basket = null)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var handler = ActivatorUtilities.CreateInstance<CreateOrderHandler>(scope.ServiceProvider, basket ?? clients, clients);
        var request = new CreateOrderRequest(checkout,
            new("Demo Customer", "Main Street", "Sarajevo", "71000", "BA", "+38761123456"),
            "Success", [new(clients.Product, 1, 100m)]);
        return (await handler.HandleAsync(user, "token", request, user, default)).Id;
    }

    private async Task Deliver(Func<CheckoutOrchestrator, Task> handle)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await handle(scope.ServiceProvider.GetRequiredService<CheckoutOrchestrator>());
    }

    private async Task<T> Next<T>()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var events = host.Services.GetRequiredService<CheckoutProbe>().For(user);
        return Assert.IsType<T>(await events.Reader.ReadAsync(timeout.Token));
    }

    private async Task<(string Order, string Saga)> Versions(Guid id)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var order = await db.Orders.SingleAsync(x => x.Id == id);
        var saga = await db.CheckoutSagas.SingleAsync(x => x.OrderId == id);
        return (Convert.ToHexString(order.RowVersion), Convert.ToHexString(saga.RowVersion));
    }

    private async Task VerifyState(Guid id, OrderStatus status, CheckoutSagaState phase, int retries = 0)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        Assert.Equal(status, (await db.Orders.SingleAsync(x => x.Id == id)).Status);
        var saga = await db.CheckoutSagas.SingleAsync(x => x.OrderId == id);
        Assert.Equal(phase, saga.CurrentState);
        Assert.Equal(retries, saga.AutomaticRecoveryAttempts);
    }

    private sealed class CheckoutClients : IBasketClient, ICatalogClient
    {
        public Guid Product { get; } = Guid.NewGuid();
        public Guid Line { get; } = Guid.NewGuid();
        public bool SynchronizeRequests { get; set; }
        private readonly TaskCompletionSource ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int arrivals;

        public Task<BasketResponse> GetBasketAsync(string authorization, CancellationToken cancellationToken) =>
            Task.FromResult(new BasketResponse([new(Product, 1, Line)], "0000000000000001"));

        public async Task<IReadOnlyDictionary<Guid, CatalogProductResponse>> GetProductsAsync(
            Guid[] productIds, CancellationToken cancellationToken)
        {
            // Both callers must pass the initial checkout lookup before either can save.
            if (SynchronizeRequests)
            {
                if (Interlocked.Increment(ref arrivals) == 2) ready.TrySetResult();
                await ready.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            }
            return new Dictionary<Guid, CatalogProductResponse> { [Product] = new(Product, "Monitor", 100m, true) };
        }
    }
}
