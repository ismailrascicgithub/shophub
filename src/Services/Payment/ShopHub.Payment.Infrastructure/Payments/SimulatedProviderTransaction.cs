namespace ShopHub.Payment.Infrastructure.Payments;

internal sealed class SimulatedProviderTransaction
{
    public Guid PaymentId { get; init; }
    public string? TransactionReference { get; init; }
    public string? FailureReason { get; init; }
}
