using PaymentEntity = ShopHub.Payment.Domain.Entities.Payment;

namespace ShopHub.Payment.Application.Features.Payments.Shared;

public sealed record PaymentResponse(
    Guid Id,
    Guid OrderId,
    decimal Amount,
    string Currency,
    string Status,
    string? TransactionReference,
    string? FailureReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ProcessedAt)
{
    public static PaymentResponse FromEntity(
        PaymentEntity payment)
    {
        return new PaymentResponse(
            payment.Id,
            payment.OrderId,
            payment.Amount,
            payment.Currency,
            payment.Status.ToString(),
            payment.TransactionReference,
            payment.FailureReason,
            payment.CreatedAt,
            payment.ProcessedAt);
    }
}