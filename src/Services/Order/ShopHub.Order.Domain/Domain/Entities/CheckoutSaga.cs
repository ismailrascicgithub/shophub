using ShopHub.Order.Domain;
using ShopHub.Order.Domain.Enums;

namespace ShopHub.Order.Domain.Entities;

public sealed class CheckoutSaga
{
    private CheckoutSaga()
    {
    }

    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public CheckoutSagaState CurrentState { get; private set; }

    public string CorrelationId { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }
    public bool PaymentCancellationRequested { get; private set; }

    public void RequestPaymentCancellation()
    {
        if (CurrentState != CheckoutSagaState.AwaitingPayment)
            throw new OrderConflictException("Payment cancellation is unavailable.");

        PaymentCancellationRequested = true;
    }

    public int AutomaticRecoveryAttempts { get; private set; }
    public DateTimeOffset? LastRecoveryAttemptAt { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public static CheckoutSaga Start(
        Guid orderId,
        string correlationId)
    {
        if (orderId == Guid.Empty)
        {
            throw new OrderRuleException(
                "Order identifier is required.");
        }

        var now = DateTimeOffset.UtcNow;

        return new CheckoutSaga
        {
            Id = orderId,
            OrderId = orderId,
            CurrentState = CheckoutSagaState.AwaitingStock,
            CorrelationId = correlationId,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public bool IsInState(CheckoutSagaState state)
    {
        return CurrentState == state;
    }

    public static bool SupportsRecovery(CheckoutSagaState state) =>
        state is CheckoutSagaState.AwaitingStock or CheckoutSagaState.AwaitingPayment or CheckoutSagaState.AwaitingStockCommit
            or CheckoutSagaState.AwaitingStockRelease;

    public bool NeedsRecoveryReview(int maxAttempts, DateTimeOffset cutoff)
    {
        return SupportsRecovery(CurrentState) &&
               AutomaticRecoveryAttempts >= maxAttempts &&
               (LastRecoveryAttemptAt ?? UpdatedAt) <= cutoff;
    }

    public void RecordCheckoutRetry(DateTimeOffset now, bool automatic)
    {
        if (automatic)
        {
            AutomaticRecoveryAttempts++;
        }

        LastRecoveryAttemptAt = now;
    }

    public void MoveTo(
        CheckoutSagaState expectedState,
        CheckoutSagaState nextState)
    {
        if (CurrentState != expectedState)
        {
            throw new OrderConflictException(
                $"Expected saga state '{expectedState}', " +
                $"but found '{CurrentState}'.");
        }

        CurrentState = nextState;
        UpdatedAt = DateTimeOffset.UtcNow;
        if (SupportsRecovery(nextState))
        {
            AutomaticRecoveryAttempts = 0;
            LastRecoveryAttemptAt = null;
        }
    }
}
