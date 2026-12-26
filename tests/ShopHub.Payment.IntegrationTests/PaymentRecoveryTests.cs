using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Payment.Features.Payments.Shared;
using Wolverine;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ShopHub.Payment.Application.Provider;
using ShopHub.Payment.Features.Payments.ProcessPayment;
using ShopHub.Payment.Infrastructure.Payments;
using ShopHub.Payment.Infrastructure.Persistence;
using PaymentEntity = ShopHub.Payment.Domain.Entities.Payment;

namespace ShopHub.Payment.IntegrationTests;

public sealed class PaymentRecoveryTests
{
    private static async Task<DbContextOptions<PaymentDbContext>> PrepareAsync()
    {
        var connection = new SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("SHOPHUB_PAYMENT_TEST_CONNECTION"));
        if (connection.InitialCatalog != "PaymentTestDb")
            throw new InvalidOperationException("SHOPHUB_PAYMENT_TEST_CONNECTION must target PaymentTestDb.");

        var options = new DbContextOptionsBuilder<PaymentDbContext>()
            .UseSqlServer(connection.ConnectionString).Options;
        await using var db = new PaymentDbContext(options);
        await db.Database.MigrateAsync();
        return options;
    }

    private static SimulatedPaymentProvider Provider(DbContextOptions<PaymentDbContext> database) =>
        new(database, Options.Create(new PaymentSimulationOptions { DelayMilliseconds = 0 }),
            NullLogger<SimulatedPaymentProvider>.Instance);

    [Fact]
    public async Task TimedOutProviderSchedulesReconciliationAndPublishesFailure()
    {
        var database = await PrepareAsync();
        var failed = new TaskCompletionSource<PaymentFailed>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddSingleton(database);
                services.AddScoped<PaymentDbContext>();
                services.AddScoped<IPaymentStore, PaymentStore>();
                services.AddScoped<PaymentProcessor>();
                services.AddScoped<IPaymentProvider, SimulatedPaymentProvider>();
                services.AddSingleton(Options.Create(new PaymentSimulationOptions { DelayMilliseconds = 5000 }));
                services.AddSingleton(TimeProvider.System);
                services.AddSingleton(new PaymentProcessingOptions
                {
                    ProviderTimeout = TimeSpan.FromSeconds(1),
                    PendingTimeout = TimeSpan.FromSeconds(2)
                });
                services.AddSingleton(failed);
            })
            .UseWolverine(options =>
            {
                options.Discovery.IncludeAssembly(typeof(ProcessPaymentHandler).Assembly);
                options.Discovery.IncludeType(typeof(FailureHandler));
            }).Build();

        await host.StartAsync();
        try
        {
            var orderId = Guid.NewGuid();
            await host.Services.GetRequiredService<IMessageBus>().SendAsync(
                new ProcessPayment(orderId, "customer", 25m, "BAM", false, "timeout-test"));
            var message = await failed.Task.WaitAsync(TimeSpan.FromSeconds(15));
            Assert.Equal(orderId, message.OrderId);
            Assert.Equal("Payment timed out.", message.Reason);
            await using var verification = new PaymentDbContext(database);
            var payment = await verification.Payments.SingleAsync(x => x.OrderId == orderId);
            Assert.Equal(message.PaymentId, payment.Id);
            Assert.Equal("Failed", payment.Status.ToString());
        }
        finally
        {
            await host.StopAsync();
        }
    }

    public static class FailureHandler
    {
        public static void Handle(PaymentFailed message, TaskCompletionSource<PaymentFailed> failed) =>
            failed.TrySetResult(message);
    }

    [Fact]
    public async Task SimulationChoiceSurvivesReloadAndCannotChangeDuringRetry()
    {
        var database = await PrepareAsync();
        var command = new ProcessPaymentCommand(Guid.NewGuid(), "customer", 25m, "BAM", true);
        await using (var first = new PaymentDbContext(database))
        {
            var processor = new PaymentProcessor(new PaymentStore(first), Provider(database),
                TimeProvider.System, new(), NullLogger<PaymentProcessor>.Instance);
            Assert.Equal("Failed", (await processor.ProcessAsync(command, default)).Status);
        }

        await using var second = new PaymentDbContext(database);
        var retry = new PaymentProcessor(new PaymentStore(second), Provider(database),
            TimeProvider.System, new(), NullLogger<PaymentProcessor>.Instance);
        Assert.Equal("Failed", (await retry.ProcessAsync(command, default)).Status);
        await Assert.ThrowsAsync<PaymentConflictException>(() =>
            retry.ProcessAsync(command with { SimulateFailure = false }, default));
    }

    [Fact]
    public async Task RestartRecoversChargeCommittedBeforePaymentUpdate()
    {
        var database = await PrepareAsync();
        var payment = PaymentEntity.Create(Guid.NewGuid(), "user", 25m, "BAM");
        await using (var first = new PaymentDbContext(database))
        {
            first.Add(payment);
            await first.SaveChangesAsync();
        }

        var charge = await Provider(database).ProcessAsync(
            new(payment.Id, payment.OrderId, 25m, "BAM", false), default);

        await using var restarted = new PaymentDbContext(database);
        var processor = new PaymentProcessor(new PaymentStore(restarted), Provider(database),
            TimeProvider.System, new(), NullLogger<PaymentProcessor>.Instance);
        var result = await processor.ProcessAsync(new(payment.OrderId, "user", 25m, "BAM", false), default);

        Assert.Equal("Succeeded", result.Status);
        Assert.Equal(charge.TransactionReference, result.TransactionReference);
        await using var verification = new PaymentDbContext(database);
        Assert.Equal(charge.TransactionReference,
            (await verification.Payments.SingleAsync(x => x.Id == payment.Id)).TransactionReference);
    }

    [Fact]
    public async Task ConcurrentExecutionAndCancellationKeepOnePermanentOutcome()
    {
        var database = await PrepareAsync();
        var request = new PaymentProviderRequest(Guid.NewGuid(), Guid.NewGuid(), 25m, "BAM", false);
        var results = await Task.WhenAll(
            Provider(database).ProcessAsync(request, default),
            Provider(database).CancelAsync(request.PaymentId, default),
            Provider(database).ProcessAsync(request, default));

        var persisted = await Provider(database).GetStatusAsync(request.PaymentId, default);
        Assert.Contains(persisted.Status, new[] { PaymentProviderStatus.Succeeded, PaymentProviderStatus.Failed });
        Assert.All(results, result => Assert.Equal(persisted, result));
    }

    [Fact]
    public async Task CancellationPreventsLateCharge()
    {
        var database = await PrepareAsync();
        var request = new PaymentProviderRequest(Guid.NewGuid(), Guid.NewGuid(), 25m, "BAM", false);
        var cancelled = await Provider(database).CancelAsync(request.PaymentId, default);
        Assert.Equal(PaymentProviderStatus.Failed, cancelled.Status);
        Assert.Equal(cancelled, await Provider(database).ProcessAsync(request, default));
    }
}
