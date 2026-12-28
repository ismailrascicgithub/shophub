using ShopHub.Order.Application.Features.Orders.CreateOrder;
using Microsoft.Extensions.Logging.Abstractions;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Order.Application;
using ShopHub.Order.Application.Clients;
using ShopHub.Order.Domain;

namespace ShopHub.UnitTests;

public sealed class CreateOrderHandlerTests
{
    private readonly CheckoutStore store = new();
    private readonly CheckoutClients clients = new();

    private CreateOrderRequest Request() => new(Guid.NewGuid(),
        new("Demo Customer", "Test Street", "Sarajevo", "71000", "BA", "+38761123456"),
        "Success", [new(clients.ProductId, 1, 100m)]);

    private CreateOrderHandler Handler(CheckoutStore target) =>
        new(target, target, target, clients, clients, NullLogger<CreateOrderHandler>.Instance);

    [Fact]
    public async Task RepeatedCheckoutReturnsOriginalWithoutReloadingBasketOrPublishingAgain()
    {
        var handler = Handler(store);
        var request = Request();
        var first = await handler.HandleAsync("customer", "token", request, "first", default);
        clients.Empty = true;
        var repeated = await handler.HandleAsync("customer", "token", request, "retry", default);

        Assert.Equal(first.Id, repeated.Id);
        Assert.Equal(clients.BasketItemId, Assert.Single(store.Created!.Items).BasketItemId);
        Assert.Equal(100m, first.TotalAmount);
        Assert.Equal("Monitor", Assert.Single(first.Items).ProductName);
        Assert.Equal(new OrderCreated(first.Id, "first"), Assert.Single(store.Saved));
        Assert.Equal(1, clients.BasketReads);
        await Assert.ThrowsAsync<OrderConflictException>(() => handler.HandleAsync("customer", "token",
            request with { PaymentOutcome = "Failure" }, "different", default));
    }

    [Fact]
    public async Task EmptyBasketCannotStartCheckout()
    {
        clients.Empty = true;
        await Assert.ThrowsAsync<OrderRuleException>(() =>
            Handler(store).HandleAsync("customer", "token", Request(), null, default));
        Assert.Null(store.Created);
        Assert.Empty(store.Saved);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("short")]
    public async Task InvalidBasketVersionStopsCheckout(string? version)
    {
        clients.Version = version;
        await Assert.ThrowsAsync<OrderDependencyException>(() =>
            Handler(store).HandleAsync("customer", "token", Request(), null, default));
        Assert.Null(store.Created);
    }

    [Fact]
    public async Task ConcurrentBasketCheckoutReportsWinningOrder()
    {
        var conflict = new CheckoutStore
        {
            SaveFailure = new OrderWriteConflictException(new Exception()),
            ActiveOrderId = Guid.NewGuid()
        };
        var error = await Assert.ThrowsAsync<BasketAlreadyOrderedException>(() =>
            Handler(conflict).HandleAsync("customer", "token", Request(), null, default));
        Assert.Equal(conflict.ActiveOrderId, error.OrderId);
        Assert.Empty(conflict.Saved);
    }

    [Theory]
    [InlineData(99, 1)]
    [InlineData(101, 1)]
    [InlineData(100, 2)]
    public async Task ChangedQuoteDoesNotStartCheckout(int price, int quantity)
    {
        var handler = Handler(store);
        var request = Request() with { ExpectedItems = [new(clients.ProductId, quantity, price)] };
        await Assert.ThrowsAsync<CheckoutChangedException>(() =>
            handler.HandleAsync("customer", "token", request, "test", default));
        Assert.Empty(store.Saved);
        Assert.Throws<OrderValidationException>(() => CreateOrderValidator.Validate(request with { ExpectedItems = null }));
    }

    private sealed class CheckoutClients : IBasketClient, ICatalogClient
    {
        public Guid BasketItemId { get; } = Guid.NewGuid();
        public Guid ProductId { get; } = Guid.NewGuid();

        public bool Empty { get; set; }
        public string? Version { get; set; } = "0000000000000001";
        public int BasketReads { get; private set; }

        public Task<BasketResponse> GetBasketAsync(string authorization, CancellationToken cancellationToken)
        {
            BasketReads++;
            return Task.FromResult(new BasketResponse(Empty ? [] : [new(ProductId, 1, BasketItemId)], Version));
        }

        public Task<IReadOnlyDictionary<Guid, CatalogProductResponse>> GetProductsAsync(
            Guid[] productIds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, CatalogProductResponse>>(
                new Dictionary<Guid, CatalogProductResponse> { [ProductId] = new(ProductId, "Monitor", 100m, true) });
    }

}
