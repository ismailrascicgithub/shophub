using Microsoft.Extensions.Logging.Abstractions;
using ShopHub.Payment.Application.Provider;
using ShopHub.Payment.Features.Payments.ProcessPayment;
using ShopHub.Payment.Features.Payments.Shared;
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
        var processor = new PaymentProcessor(new InMemoryPaymentStore(), provider, NullLogger<PaymentProcessor>.Instance);
        var command = new ProcessPaymentCommand(Guid.NewGuid(), "customer", 249.99m, "BAM", simulateFailure);

        var first = await processor.ProcessAsync(command, CancellationToken.None);
        var repeated = await processor.ProcessAsync(command, CancellationToken.None);

        Assert.Equal(expectedStatus, first.Status);
        Assert.Equal(first, repeated);
        Assert.Equal(1, provider.Calls);
    }

    [Fact]
    public async Task ChangedAmountForSameOrderIsRejectedBeforeAnotherProviderCall()
    {
        var provider = new RecordingProvider();
        var processor = new PaymentProcessor(new InMemoryPaymentStore(), provider, NullLogger<PaymentProcessor>.Instance);
        var command = new ProcessPaymentCommand(Guid.NewGuid(), "customer", 249.99m, "BAM", false);
        await processor.ProcessAsync(command, CancellationToken.None);

        await Assert.ThrowsAsync<PaymentConflictException>(() =>
            processor.ProcessAsync(command with { Amount = 99m }, CancellationToken.None));

        Assert.Equal(1, provider.Calls);
    }

    private sealed class RecordingProvider : IPaymentProvider
    {
        public int Calls { get; private set; }

        public Task<PaymentProviderResult> ProcessAsync(PaymentProviderRequest request, CancellationToken cancellationToken)
        {
            Calls++;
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

        public Task<(OrderPayment Payment, bool Created)> InsertOrLoadAsync(
            OrderPayment payment, CancellationToken cancellationToken)
        {
            var created = payments.TryAdd(payment.OrderId, payment);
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
