using ShopHub.Basket.Application.Features.Baskets;
using ShopHub.Basket.Application.Features.Checkout;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using ShopHub.Basket.Application.Catalog;
using ShopHub.Basket.Domain;
using ShopHub.Basket.Domain.Entities;
using ShopHub.Basket.Infrastructure.Messaging;
using ShopHub.Basket.Infrastructure.Persistence;
using ShopHub.Contracts.Checkout.V1;
using CustomerBasket = ShopHub.Basket.Domain.Entities.Basket;

namespace ShopHub.Basket.IntegrationTests;

public sealed class OrderConfirmedTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ConfirmationOnlyChangesOriginalLineOnce(bool replace, bool sameProduct)
    {
        await using var application = BuildApplication();

        var basket = CustomerBasket.Create(Guid.NewGuid().ToString("N"));
        var productId = Guid.NewGuid();
        basket.AddItem(productId, 3);
        var confirmation = new OrderConfirmed(
            Guid.NewGuid(), basket.UserId, [new CheckoutItem(productId, 1, basket.Items.Single().Id)], "basket-confirmation-test");

        await using (var scope = application.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BasketDbContext>();
            await db.Database.MigrateAsync();
            db.Baskets.Add(basket);
            await db.SaveChangesAsync();
        }

        try
        {
            var extra = Guid.NewGuid();
            await using (var scope = application.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BasketDbContext>();
                var tracked = await db.Baskets.Include(b => b.Items).SingleAsync(b => b.Id == basket.Id);
                if (replace) tracked.Clear();
                else tracked.AddItem(extra, 2);
                await db.SaveChangesAsync();
            }

            string initialVersion;
            await using (var scope = application.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BasketDbContext>();
                var tracked = await db.Baskets.Include(b => b.Items).SingleAsync(b => b.Id == basket.Id);
                if (replace) tracked.AddItem(sameProduct ? productId : extra, 2);
                else Assert.True(tracked.RemoveItem(extra));
                await db.SaveChangesAsync();
                initialVersion = Convert.ToHexString(tracked.RowVersion);
            }
            var firstVersion = await ApplyAndVerifyAsync();
            var repeatedVersion = await ApplyAndVerifyAsync();

            if (replace) Assert.Equal(initialVersion, firstVersion);
            else Assert.NotEqual(initialVersion, firstVersion);
            Assert.Equal(firstVersion, repeatedVersion);
        }
        finally
        {
            await using var scope = application.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BasketDbContext>();
            await db.ProcessedCheckouts.Where(item => item.OrderId == confirmation.OrderId).ExecuteDeleteAsync();
            await db.Baskets.Where(item => item.Id == basket.Id).ExecuteDeleteAsync();
        }

        async Task<string> ApplyAndVerifyAsync()
        {
            await using var scope = application.Services.CreateAsyncScope();
            var store = scope.ServiceProvider.GetRequiredService<IConfirmedCheckoutStore>();
            await OrderConfirmedHandler.Handle(confirmation, store, NullLogger<OrderConfirmed>.Instance, CancellationToken.None);
            var db = scope.ServiceProvider.GetRequiredService<BasketDbContext>();
            var saved = await db.Baskets.AsNoTracking().Include(item => item.Items)
                .SingleAsync(item => item.Id == basket.Id);

            Assert.Equal(2, Assert.Single(saved.Items).Quantity);
            Assert.Equal(1, await db.ProcessedCheckouts.CountAsync(item => item.OrderId == confirmation.OrderId));
            return Convert.ToHexString(saved.RowVersion);
        }
    }

    [Fact]
    public async Task StaleQuantityChangeCannotUndoPurchasedQuantityRemoval()
    {
        await using var app = BuildApplication();
        await using var editor = app.Services.CreateAsyncScope();
        var db = editor.ServiceProvider.GetRequiredService<BasketDbContext>();
        await db.Database.MigrateAsync();
        var basket = CustomerBasket.Create(Guid.NewGuid().ToString("N"));
        var product = Guid.NewGuid();
        basket.AddItem(product, 3);
        db.Baskets.Add(basket);
        await db.SaveChangesAsync();

        var orderId = Guid.NewGuid();
        try
        {
            await using var processor = app.Services.CreateAsyncScope();
            var store = processor.ServiceProvider.GetRequiredService<IConfirmedCheckoutStore>();
            var line = new CheckoutItem(product, 1, Assert.Single(basket.Items).Id);
            var result = await store.ApplyOnceAsync(new OrderConfirmed(orderId, basket.UserId, [line], "test"), default);
            Assert.Equal(ConfirmationStatus.Changed, result.Status);

            var repository = editor.ServiceProvider.GetRequiredService<IBasketRepository>();
            basket.ChangeQuantity(product, 4);
            await Assert.ThrowsAsync<BasketConflictException>(() => repository.SaveAsync(basket, default));
            var saved = await repository.GetAsync(basket.UserId, default);
            Assert.NotNull(saved);
            Assert.Equal(2, Assert.Single(saved.Items).Quantity);
        }
        finally
        {
            await db.ProcessedCheckouts.Where(x => x.OrderId == orderId).ExecuteDeleteAsync();
            await db.Baskets.Where(x => x.Id == basket.Id).ExecuteDeleteAsync();
        }
    }

    [Theory]
    [InlineData(ConfirmationStatus.Changed, 1)]
    [InlineData(ConfirmationStatus.Changed, 5)]
    [InlineData(ConfirmationStatus.NoMatch, 1)]
    [InlineData(ConfirmationStatus.EmptyBasket, 1)]
    [InlineData(ConfirmationStatus.BasketNotFound, 1)]
    public async Task LogsCommittedChangesAndSkipsDuplicateWarnings(ConfirmationStatus status, int purchased)
    {
        await using var app = BuildApplication();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BasketDbContext>();
        await db.Database.MigrateAsync();
        var basket = CustomerBasket.Create(Guid.NewGuid().ToString("N"));
        var product = Guid.NewGuid();
        if (status is ConfirmationStatus.Changed or ConfirmationStatus.NoMatch)
            basket.AddItem(product, 3);
        if (status != ConfirmationStatus.BasketNotFound)
        {
            db.Baskets.Add(basket);
            await db.SaveChangesAsync();
        }

        var originalVersion = basket.RowVersion;
        var lineId = status == ConfirmationStatus.Changed ? basket.Items.Single().Id : Guid.NewGuid();
        var message = new OrderConfirmed(Guid.NewGuid(), basket.UserId,
            [new(product, 1), new(product, purchased, lineId)], "mixed-confirmation");
        var logger = new ConfirmationLogger();
        try
        {
            await ProcessAsync();
            var warning = Assert.Single(logger.Entries, x => x.Level == LogLevel.Warning);
            Assert.Equal(1, warning.Fields["LegacyItems"]);
            var info = Assert.Single(logger.Entries, x => x.Level == LogLevel.Information);
            if (status == ConfirmationStatus.Changed)
            {
                Assert.Equal(lineId, info.Fields["BasketItemId"]);
                Assert.Equal(product, info.Fields["ProductId"]);
                Assert.Equal(purchased == 1 ? "reduced" : "removed", info.Fields["Action"]);
                Assert.Equal(3, info.Fields["PreviousQuantity"]);
                Assert.Equal(purchased == 1 ? 1 : 3, info.Fields["RemovedQuantity"]);
                Assert.Equal(purchased == 1 ? 2 : 0, info.Fields["RemainingQuantity"]);
            }
            else
            {
                Assert.Equal(status, info.Fields["Reason"]);
                Assert.False(info.Fields.ContainsKey("RemovedQuantity"));
            }

            logger.Entries.Clear();
            await ProcessAsync();
            Assert.Equal(LogLevel.Debug, Assert.Single(logger.Entries).Level);
            var saved = await db.Baskets.AsNoTracking().Include(x => x.Items)
                .SingleOrDefaultAsync(x => x.Id == basket.Id);
            if (status == ConfirmationStatus.BasketNotFound)
                Assert.Null(saved);
            else
            {
                Assert.NotNull(saved);
                if (status != ConfirmationStatus.Changed)
                    Assert.Equal(originalVersion, saved.RowVersion);
                Assert.Equal(status switch
                {
                    ConfirmationStatus.Changed => Math.Max(0, 3 - purchased),
                    ConfirmationStatus.NoMatch => 3,
                    _ => 0
                }, saved.Items.Sum(x => x.Quantity));
            }
        }
        finally
        {
            await db.ProcessedCheckouts.Where(x => x.OrderId == message.OrderId).ExecuteDeleteAsync();
            await db.Baskets.Where(x => x.Id == basket.Id).ExecuteDeleteAsync();
        }

        async Task ProcessAsync()
        {
            await using var consumer = app.Services.CreateAsyncScope();
            var store = consumer.ServiceProvider.GetRequiredService<IConfirmedCheckoutStore>();
            await OrderConfirmedHandler.Handle(message, store, logger, default);
        }
    }

    private sealed class ConfirmationLogger : ILogger<OrderConfirmed>
    {
        public List<(LogLevel Level, Dictionary<string, object?> Fields)> Entries { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var fields = Assert.IsAssignableFrom<IEnumerable<KeyValuePair<string, object?>>>(state);
            Entries.Add((level, fields.ToDictionary()));
        }
    }

    [Fact]
    public async Task StockLimitsCombinedQuantityAndCheckoutButAllowsCorrections()
    {
        await using var app = BuildApplication();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BasketDbContext>();
        await db.Database.MigrateAsync();
        var repo = scope.ServiceProvider.GetRequiredService<IBasketRepository>();
        var clients = new ProductClients { Available = 3 };
        var service = new BasketService(repo, clients, clients);
        var user = Guid.NewGuid().ToString("N");
        var product = Guid.NewGuid();
        try
        {
            await service.AddItemAsync(user, product, 3, default);
            var snapshot = await service.GetCheckoutAsync(user, default);
            await Assert.ThrowsAsync<BasketBusinessRuleException>(() => service.AddItemAsync(user, product, 1, default));
            await Assert.ThrowsAsync<BasketBusinessRuleException>(() => service.UpdateItemAsync(user, product, 4, default));
            Assert.Equal(snapshot.Version, (await service.GetCheckoutAsync(user, default)).Version);
            clients.Available = 0;
            await Assert.ThrowsAsync<BasketBusinessRuleException>(() => service.GetCheckoutAsync(user, default));
            await service.UpdateItemAsync(user, product, 2, default);
            Assert.Equal(2, Assert.Single((await repo.GetAsync(user, default))!.Items).Quantity);
            await service.RemoveItemAsync(user, product, default);
            Assert.Empty((await service.GetCheckoutAsync(user, default)).Items);
        }
        finally
        {
            await db.Baskets.Where(x => x.UserId == user).ExecuteDeleteAsync();
        }
    }

    private sealed class ProductClients : ICatalogClient, IStockClient
    {
        public int Available { get; set; }
        public Task<int> GetAvailableAsync(Guid productId, CancellationToken cancellationToken) =>
            Task.FromResult(Available);
        public Task<CatalogProductResponse?> GetProductAsync(Guid productId, CancellationToken cancellationToken) =>
            Task.FromResult<CatalogProductResponse?>(new(productId, Guid.NewGuid(), "Office", "Desk Organizer",
                "Test", "HOME-003", 19.99m, null, true, default, default));
    }

    private static WebApplication BuildApplication()
    {
        var connectionString = Environment.GetEnvironmentVariable("SHOPHUB_BASKET_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString) ||
            !string.Equals(new SqlConnectionStringBuilder(connectionString).InitialCatalog,
                "BasketTestDb", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("SHOPHUB_BASKET_TEST_CONNECTION must point to BasketTestDb.");
        }

        var builder = WebApplication.CreateBuilder();
        builder.Configuration["ConnectionStrings:Database"] = connectionString;
        builder.AddBasketPersistence();
        return builder.Build();
    }
}
