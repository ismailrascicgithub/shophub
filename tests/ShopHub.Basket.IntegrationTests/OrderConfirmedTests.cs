using ShopHub.Basket.Application.Features.Checkout;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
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
        await using var application = builder.Build();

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
}
