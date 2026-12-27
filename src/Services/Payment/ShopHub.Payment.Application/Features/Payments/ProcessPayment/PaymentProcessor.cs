using ShopHub.Payment.Application.Features.Payments.Shared;
using Microsoft.Extensions.Logging;
using ShopHub.Payment.Domain.Enums;
using ShopHub.Payment.Application.Provider;
using PaymentEntity = ShopHub.Payment.Domain.Entities.Payment;

namespace ShopHub.Payment.Application.Features.Payments.ProcessPayment;

public sealed class PaymentProcessor(
    IPaymentStore store,
    IPaymentProvider paymentProvider,
    TimeProvider clock,
    PaymentProcessingOptions options,
    ILogger<PaymentProcessor> logger)
{
    public async Task<PaymentResponse?> ProcessAsync(
        ProcessPaymentCommand command,
        CancellationToken cancellationToken)
    {
        var payment = await store.FindAsync(command.OrderId, cancellationToken);
        var created = false;

        if (payment is null)
        {
            // A delayed delivery must not even start a Pending timeout during review.
            if (!command.CancelRequested && clock.GetUtcNow() >= command.ChargeBefore)
                return null;

            var candidate = PaymentEntity.Create(
                command.OrderId,
                command.UserId,
                command.Amount,
                command.Currency);

            (payment, created) = await store.InsertOrLoadAsync(candidate, command.SimulateFailure, cancellationToken);
        }

        EnsureSamePayment(payment, command);

        if (payment.Status != PaymentStatus.Pending)
        {
            return PaymentResponse.FromEntity(payment);
        }

        var result = command.CancelRequested
            ? await CallAsync(payment.Id, token => paymentProvider.CancelAsync(payment.Id, token, byAdministrator: true), cancellationToken)
            : await ResolveAsync(payment, created, command, cancellationToken);
        if (result.Status is not (PaymentProviderStatus.Succeeded or PaymentProviderStatus.Failed))
        {
            return PaymentResponse.FromEntity(payment);
        }

        if (result.Status == PaymentProviderStatus.Succeeded)
        {
            payment.MarkSucceeded(
                result.TransactionReference ??
                throw new InvalidOperationException(
                    "Payment reference is missing."));
        }
        else
        {
            payment.MarkFailed(
                result.FailureReason ??
                "Payment was declined.");
        }

        if (!await store.TrySaveAsync(cancellationToken))
        {
            if (!await store.TryReloadAsync(payment, cancellationToken) ||
                payment.Status == PaymentStatus.Pending)
            {
                throw new PaymentConflictException(
                    "Payment processing was interrupted. Retry the operation.");
            }

            EnsureSamePayment(payment, command);
        }

        logger.LogInformation(
            "Payment {PaymentId} for order {OrderId} " +
            "completed with status {PaymentStatus}",
            payment.Id,
            payment.OrderId,
            payment.Status);

        return PaymentResponse.FromEntity(payment);
    }

    private async Task<PaymentProviderResult> ResolveAsync(
        PaymentEntity payment, bool created, ProcessPaymentCommand command, CancellationToken cancellationToken)
    {
        var deadline = payment.CreatedAt + options.PendingTimeout;
        if (!created)
        {
            logger.LogInformation("Checking pending payment {PaymentId}", payment.Id);
            var status = await CallAsync(payment.Id,
                token => paymentProvider.GetStatusAsync(payment.Id, token), cancellationToken);
            if (status.Status is not (PaymentProviderStatus.Missing or PaymentProviderStatus.Pending))
            {
                return status;
            }

            if (clock.GetUtcNow() >= deadline)
            {
                logger.LogWarning("Requesting cancellation of expired payment {PaymentId}", payment.Id);
                return await CallAsync(payment.Id,
                    token => paymentProvider.CancelAsync(payment.Id, token), cancellationToken);
            }

            if (status.Status == PaymentProviderStatus.Pending)
            {
                return status;
            }
        }

        // Reconciliation is safe even after the right to initiate a charge expires.
        if (clock.GetUtcNow() >= command.ChargeBefore)
            return new(PaymentProviderStatus.Unknown, null, null);

        var request = new PaymentProviderRequest(payment.Id, payment.OrderId,
            payment.Amount, payment.Currency, command.SimulateFailure, command.ChargeBefore);
        return await CallAsync(payment.Id,
            token => paymentProvider.ProcessAsync(request, token), cancellationToken);
    }

    private async Task<PaymentProviderResult> CallAsync(
        Guid paymentId, Func<CancellationToken, Task<PaymentProviderResult>> operation,
        CancellationToken cancellationToken)
    {
        using var timeout = new CancellationTokenSource(options.ProviderTimeout, clock);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellationToken);
        try
        {
            return await operation(linked.Token).WaitAsync(linked.Token);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Provider outcome unknown for payment {PaymentId}, timed out: {TimedOut}",
                paymentId, timeout.IsCancellationRequested);
            return new(PaymentProviderStatus.Unknown, null, null);
        }
    }

    private void EnsureSamePayment(
        PaymentEntity payment,
        ProcessPaymentCommand command)
    {
        if (payment.UserId != command.UserId ||
            payment.Amount != command.Amount ||
            payment.Currency != command.Currency ||
            store.SimulatesFailure(payment) != command.SimulateFailure)
        {
            throw new PaymentConflictException(
                "A payment already exists for this order " +
                "with different payment data.");
        }
    }
}
