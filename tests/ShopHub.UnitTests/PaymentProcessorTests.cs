using ShopHub.Payment.Application.Features.Payments.Shared;
using ShopHub.Payment.Application.Features.Payments.ProcessPayment;
using Microsoft.Extensions.Logging.Abstractions;
using ShopHub.Payment.Application.Provider;
using OrderPayment = ShopHub.Payment.Domain.Entities.Payment;

namespace ShopHub.UnitTests;

public sealed class PaymentProcessorTests
{
    [Theory]
    [InlineData(false, "Succeeded")]
    [InlineData(true, "Failed")]
    public async Task RepeatedCommandReturnsExistingOutcomeWithoutCallingProviderAgain(
        bool simulateFailure, string expectedStatus)
    {
        var provider = new RecordingProvider();
        var processor = CreateProcessor(provider);
        var command = new ProcessPaymentCommand(Guid.NewGuid(), "customer", 249.99m, "BAM", simulateFailure, DateTimeOffset.MaxValue);

        var first = await processor.ProcessAsync(command, CancellationToken.None);
        var repeated = await processor.ProcessAsync(command, CancellationToken.None);

        Assert.Equal(expectedStatus, first!.Status);
        Assert.Equal(first, repeated);
        Assert.Equal(1, provider.Calls);
    }

    [Fact]
    public async Task ChangedAmountForSameOrderIsRejectedBeforeAnotherProviderCall()
    {
        var provider = new RecordingProvider();
        var processor = CreateProcessor(provider);
        var command = new ProcessPaymentCommand(Guid.NewGuid(), "customer", 249.99m, "BAM", false, DateTimeOffset.MaxValue);
        await processor.ProcessAsync(command, CancellationToken.None);

        await Assert.ThrowsAsync<PaymentConflictException>(() =>
            processor.ProcessAsync(command with { Amount = 99m }, CancellationToken.None));

        Assert.Equal(1, provider.Calls);
    }

    private static PaymentProcessor CreateProcessor(RecordingProvider provider, TimeProvider? clock = null,
        PaymentProcessingOptions? options = null) =>
        new(new InMemoryPaymentStore(), provider, clock ?? TimeProvider.System,
            options ?? new(), NullLogger<PaymentProcessor>.Instance);

    private static ProcessPaymentCommand NewCommand() =>
        new(Guid.NewGuid(), "customer", 249.99m, "BAM", false, DateTimeOffset.MaxValue);

    [Theory]
    [InlineData(PaymentProviderStatus.Succeeded, "Succeeded", 1)]
    [InlineData(PaymentProviderStatus.Failed, "Failed", 1)]
    [InlineData(PaymentProviderStatus.Missing, "Succeeded", 2)]
    [InlineData(PaymentProviderStatus.Unknown, "Pending", 1)]
    [InlineData(PaymentProviderStatus.Pending, "Pending", 1)]
    public async Task RetryReconcilesInterruptedPayment(
        PaymentProviderStatus status, string expected, int calls)
    {
        var provider = new RecordingProvider { Interrupt = true, Status = status };
        var processor = CreateProcessor(provider);
        var command = NewCommand();
        var first = await processor.ProcessAsync(command, default);
        Assert.Equal("Pending", first!.Status);

        provider.Interrupt = false;
        var result = await processor.ProcessAsync(command, default);

        Assert.Equal(expected, result!.Status);
        Assert.Equal(first.Id, result.Id);
        Assert.Equal(first.Id, provider.LastKey);
        Assert.Equal(calls, provider.Calls);
        Assert.Equal(1, provider.Queries);
        if (status == PaymentProviderStatus.Succeeded)
            Assert.Equal("original", result.TransactionReference);
    }

    [Theory]
    [InlineData(PaymentProviderStatus.Pending, PaymentProviderStatus.Failed, "Failed", 1)]
    [InlineData(PaymentProviderStatus.Missing, PaymentProviderStatus.Failed, "Failed", 1)]
    [InlineData(PaymentProviderStatus.Pending, PaymentProviderStatus.Succeeded, "Succeeded", 1)]
    [InlineData(PaymentProviderStatus.Pending, PaymentProviderStatus.Unknown, "Pending", 1)]
    [InlineData(PaymentProviderStatus.Unknown, PaymentProviderStatus.Unknown, "Pending", 0)]
    [InlineData(PaymentProviderStatus.Succeeded, PaymentProviderStatus.Unknown, "Succeeded", 0)]
    public async Task ExpiryRequiresDefinitiveProviderOutcome(PaymentProviderStatus status,
        PaymentProviderStatus cancellation, string expected, int cancellations)
    {
        var provider = new RecordingProvider { Interrupt = true, Status = status, Cancellation = cancellation };
        var clock = new TestClock();
        var processor = CreateProcessor(provider, clock);
        var command = NewCommand();
        var first = await processor.ProcessAsync(command, default);
        clock.Now = first!.CreatedAt.AddSeconds(30);
        var result = await processor.ProcessAsync(command, default);

        Assert.Equal(expected, result!.Status);
        Assert.Equal(cancellations, provider.Cancellations);
        Assert.Equal(1, provider.Calls);
    }

    [Fact]
    public async Task ProviderTimeoutAllowsLaterRecovery()
    {
        var provider = new RecordingProvider { Stall = true, Status = PaymentProviderStatus.Succeeded };
        var processor = CreateProcessor(provider, options: new() { ProviderTimeout = TimeSpan.FromMilliseconds(50) });
        var command = NewCommand();
        Assert.Equal("Pending", (await processor.ProcessAsync(command, default))!.Status);
        Assert.Equal("Succeeded", (await processor.ProcessAsync(command, default))!.Status);
        Assert.Equal(1, provider.Calls);
    }

    [Fact]
    public async Task CallerCancellationPropagates()
    {
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        var processor = CreateProcessor(new RecordingProvider { Stall = true });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => processor.ProcessAsync(NewCommand(), stop.Token));
    }

    [Theory]
    [InlineData(PaymentProviderStatus.Succeeded, "Succeeded")]
    [InlineData(PaymentProviderStatus.Failed, "Failed")]
    [InlineData(PaymentProviderStatus.Unknown, "Pending")]
    public async Task AdminCancellationNeverStartsANewCharge(PaymentProviderStatus outcome, string expected)
    {
        var provider = new RecordingProvider { Cancellation = outcome };
        var processor = CreateProcessor(provider);
        var result = await processor.ProcessAsync(NewCommand() with { CancelRequested = true }, default);
        Assert.Equal(expected, result!.Status);
        Assert.Equal(1, provider.Cancellations);
        Assert.Equal(0, provider.Calls);
    }

    [Fact]
    public async Task ReviewDoesNotCreatePendingPaymentAndOnlyFreshPermissionCanCharge()
    {
        var clock = new TestClock();
        var provider = new RecordingProvider();
        var processor = CreateProcessor(provider, clock);
        var stale = NewCommand() with { ChargeBefore = clock.Now };
        Assert.Null(await processor.ProcessAsync(stale, default));
        Assert.Null(await processor.ProcessAsync(stale with { ChargeBefore = default }, default));
        Assert.Equal(0, provider.Calls);

        var retry = stale with { ChargeBefore = clock.Now.AddSeconds(10) };
        var paid = await processor.ProcessAsync(retry, default);
        Assert.Equal("Succeeded", paid!.Status);
        Assert.Equal(paid, await processor.ProcessAsync(stale, default));
        Assert.Equal(1, provider.Calls);
    }

    [Theory]
    [InlineData(PaymentProviderStatus.Missing, "Pending")]
    [InlineData(PaymentProviderStatus.Succeeded, "Succeeded")]
    public async Task ExpiredPermissionOnlyReconcilesInterruptedCharge(PaymentProviderStatus status, string expected)
    {
        var provider = new RecordingProvider { Interrupt = true, Status = status };
        var processor = CreateProcessor(provider);
        var command = NewCommand();
        await processor.ProcessAsync(command, default);
        provider.Interrupt = false;
        var result = await processor.ProcessAsync(command with { ChargeBefore = default }, default);
        Assert.Equal(expected, result!.Status);
        Assert.Equal(1, provider.Calls);
        Assert.Equal(1, provider.Queries);
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class RecordingProvider : IPaymentProvider
    {
        public bool Interrupt { get; set; }
        public bool Stall { get; init; }
        public Guid LastKey { get; private set; }
        public PaymentProviderStatus Status { get; init; }
        public PaymentProviderStatus Cancellation { get; init; }
        public int Queries { get; private set; }
        public int Cancellations { get; private set; }

        public Task<PaymentProviderResult> GetStatusAsync(Guid paymentId, CancellationToken cancellationToken)
        {
            Queries++;
            LastKey = paymentId;
            return Task.FromResult(new PaymentProviderResult(Status, "original", "declined"));
        }

        public Task<PaymentProviderResult> CancelAsync(Guid paymentId, CancellationToken cancellationToken, bool byAdministrator = false)
        {
            Cancellations++;
            return Task.FromResult(new PaymentProviderResult(Cancellation, "original", "expired"));
        }

        public int Calls { get; private set; }

        public Task<PaymentProviderResult> ProcessAsync(PaymentProviderRequest request, CancellationToken cancellationToken)
        {
            Calls++;
            LastKey = request.PaymentId;
            if (Interrupt) throw new IOException("Lost response");
            if (Stall) return new TaskCompletionSource<PaymentProviderResult>().Task.WaitAsync(cancellationToken);
            return Task.FromResult(request.SimulateFailure
                ? PaymentProviderResult.Failure("Declined")
                : PaymentProviderResult.Success("SIM-confirmed"));
        }
    }

    private sealed class InMemoryPaymentStore : IPaymentStore
    {
        private readonly Dictionary<Guid, OrderPayment> payments = [];

        public Task<OrderPayment?> FindAsync(Guid orderId, CancellationToken cancellationToken) =>
            Task.FromResult(payments.GetValueOrDefault(orderId));

        private readonly Dictionary<Guid, bool> outcomes = [];
        public bool SimulatesFailure(OrderPayment payment) => outcomes[payment.Id];

        public Task<(OrderPayment Payment, bool Created)> InsertOrLoadAsync(
            OrderPayment payment, bool simulateFailure, CancellationToken cancellationToken)
        {
            var created = payments.TryAdd(payment.OrderId, payment);
            if (created) outcomes.Add(payment.Id, simulateFailure);
            return Task.FromResult((payments[payment.OrderId], created));
        }

        public Task<bool> TrySaveAsync(CancellationToken cancellationToken) => Task.FromResult(true);

        public Task<OrderPayment?> FindVisibleAsync(
            Guid orderId, string userId, bool isAdmin, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> TryReloadAsync(OrderPayment payment, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
