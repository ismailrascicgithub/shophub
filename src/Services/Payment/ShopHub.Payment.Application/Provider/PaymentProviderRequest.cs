namespace ShopHub.Payment.Application.Provider;

public sealed record PaymentProviderRequest(
    Guid PaymentId,
    Guid OrderId,
    decimal Amount,
    string Currency,
    bool SimulateFailure,
    DateTimeOffset ChargeBefore);