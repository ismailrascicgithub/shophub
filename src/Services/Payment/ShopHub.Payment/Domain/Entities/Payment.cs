using ShopHub.Common.Exceptions;
using ShopHub.Payment.Domain.Enums;

namespace ShopHub.Payment.Domain.Entities;

public sealed class Payment
{
    private Payment()
    {
    }

    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public string UserId { get; private set; } = string.Empty;

    public decimal Amount { get; private set; }

    public string Currency { get; private set; } = string.Empty;

    public PaymentStatus Status { get; private set; }

    public bool SimulateFailure { get; private set; }

    public string? TransactionReference { get; private set; }

    public string? FailureReason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ProcessedAt { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public static Payment Create(
        Guid orderId,
        string userId,
        decimal amount,
        string currency,
        bool simulateFailure)
    {
        if (orderId == Guid.Empty)
        {
            throw new BusinessRuleException(
                "Order identifier is required.");
        }

        if (string.IsNullOrWhiteSpace(userId) ||
            userId.Length > 255)
        {
            throw new BusinessRuleException(
                "Payment owner is invalid.");
        }

        if (amount < 0 ||
            amount > 9999999999999999.99m ||
            decimal.Round(amount, 2) != amount)
        {
            throw new BusinessRuleException(
                "Payment amount is invalid.");
        }

        if (!string.Equals(
                currency,
                "BAM",
                StringComparison.Ordinal))
        {
            throw new BusinessRuleException(
                "Unsupported payment currency.");
        }

        return new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            UserId = userId,
            Amount = amount,
            Currency = currency,
            SimulateFailure = simulateFailure,
            Status = PaymentStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void MarkSucceeded(string transactionReference)
    {
        EnsurePending();

        if (string.IsNullOrWhiteSpace(transactionReference) ||
            transactionReference.Length > 100)
        {
            throw new BusinessRuleException(
                "Transaction reference is invalid.");
        }

        Status = PaymentStatus.Succeeded;
        TransactionReference = transactionReference;
        ProcessedAt = DateTimeOffset.UtcNow;
    }

    public void MarkFailed(string failureReason)
    {
        EnsurePending();

        if (string.IsNullOrWhiteSpace(failureReason) ||
            failureReason.Length > 500)
        {
            throw new BusinessRuleException(
                "Payment failure reason is invalid.");
        }

        Status = PaymentStatus.Failed;
        FailureReason = failureReason;
        ProcessedAt = DateTimeOffset.UtcNow;
    }

    private void EnsurePending()
    {
        if (Status != PaymentStatus.Pending)
        {
            throw new BusinessRuleException(
                "The payment has already been processed.");
        }
    }
}