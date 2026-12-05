namespace ShopHub.Payment.Infrastructure.Payments;

public sealed record PaymentProviderResult(
    bool IsSuccessful,
    string? TransactionReference,
    string? FailureReason)
{
    public static PaymentProviderResult Success(
        string transactionReference)
    {
        return new PaymentProviderResult(
            true,
            transactionReference,
            null);
    }

    public static PaymentProviderResult Failure(
        string failureReason)
    {
        return new PaymentProviderResult(
            false,
            null,
            failureReason);
    }
}