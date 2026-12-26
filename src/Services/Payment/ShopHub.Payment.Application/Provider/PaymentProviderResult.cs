namespace ShopHub.Payment.Application.Provider;

public enum PaymentProviderStatus { Missing, Pending, Succeeded, Failed, Unknown }

public sealed record PaymentProviderResult(
    PaymentProviderStatus Status,
    string? TransactionReference,
    string? FailureReason)
{
    public static PaymentProviderResult Success(
        string transactionReference)
    {
        return new PaymentProviderResult(
            PaymentProviderStatus.Succeeded,
            transactionReference,
            null);
    }

    public static PaymentProviderResult Failure(
        string failureReason)
    {
        return new PaymentProviderResult(
            PaymentProviderStatus.Failed,
            null,
            failureReason);
    }
}
