using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Order.Application;
using ShopHub.Order.Application.Features.Checkout;
using ShopHub.Order.Infrastructure.Persistence;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.SqlServer;

namespace ShopHub.Order.IntegrationTests;

public sealed class CheckoutHost : IAsyncLifetime
{
    private IHost host = null!;
    public IServiceProvider Services => host.Services;

    public async Task InitializeAsync()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("SHOPHUB_ORDER_TEST_CONNECTION"));
        if (connection.InitialCatalog != "OrderTestDb")
            throw new InvalidOperationException("SHOPHUB_ORDER_TEST_CONNECTION must target OrderTestDb.");

        host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddDbContext<OrderDbContext>(db => db.UseSqlServer(connection.ConnectionString));
                services.AddScoped<OrderSession>();
                services.AddScoped<IOrderRepository, OrderRepository>();
                services.AddScoped<ICheckoutSagaRepository, CheckoutSagaRepository>();
                services.AddScoped<IIntegrationEventPublisher, IntegrationEventPublisher>();
                services.AddScoped<IUnitOfWork, OrderUnitOfWork>();
                services.AddScoped<CheckoutOrchestrator>();
                services.AddScoped<CheckoutRetry>();
                services.AddSingleton(new CheckoutRecoveryOptions { RetryDelay = TimeSpan.FromSeconds(1) });
                services.AddSingleton<CheckoutProbe>();
            })
            .UseWolverine(options =>
            {
                options.Discovery.DisableConventionalDiscovery();
                options.Discovery.IncludeType<CheckoutProbeHandler>();
                options.PersistMessagesWithSqlServer(connection.ConnectionString, "wolverine");
                options.UseEntityFrameworkCoreTransactions();
                options.Policies.UseDurableLocalQueues();
            }).Build();

        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<OrderDbContext>().Database.MigrateAsync();
        await host.StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (host is null) return;
        await host.StopAsync();
        host.Dispose();
    }
}

public sealed class CheckoutProbe
{
    private readonly ConcurrentDictionary<string, Channel<object>> streams = new();

    public Channel<object> For(string correlationId) =>
        streams.GetOrAdd(correlationId, _ => Channel.CreateUnbounded<object>());
}

// Observe messages flushed by the production outbox without contacting the development broker.
public sealed class CheckoutProbeHandler
{
    public static void Handle(OrderCreated message, CheckoutProbe probe) =>
        probe.For(message.CorrelationId).Writer.TryWrite(message);
    public static void Handle(ReserveStock message, CheckoutProbe probe) =>
        probe.For(message.CorrelationId).Writer.TryWrite(message);
    public static void Handle(ProcessPayment message, CheckoutProbe probe) =>
        probe.For(message.CorrelationId).Writer.TryWrite(message);
    public static void Handle(CommitStock message, CheckoutProbe probe) =>
        probe.For(message.CorrelationId).Writer.TryWrite(message);
    public static void Handle(ReleaseStock message, CheckoutProbe probe) =>
        probe.For(message.CorrelationId).Writer.TryWrite(message);
    public static void Handle(OrderConfirmed message, CheckoutProbe probe) =>
        probe.For(message.CorrelationId).Writer.TryWrite(message);
    public static void Handle(OrderCancelled message, CheckoutProbe probe) =>
        probe.For(message.CorrelationId).Writer.TryWrite(message);
}
