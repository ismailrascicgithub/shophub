using ShopHub.Common.Exceptions;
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

    public byte[] RowVersion { get; private set; } = [];

    public static CheckoutSaga Start(
        Guid orderId,
        string correlationId)
    {
        if (orderId == Guid.Empty)
        {
            throw new BusinessRuleException(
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

    public void MoveTo(
        CheckoutSagaState expectedState,
        CheckoutSagaState nextState)
    {
        if (CurrentState != expectedState)
        {
            throw new ConflictException(
                $"Expected saga state '{expectedState}', " +
                $"but found '{CurrentState}'.");
        }

        CurrentState = nextState;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}