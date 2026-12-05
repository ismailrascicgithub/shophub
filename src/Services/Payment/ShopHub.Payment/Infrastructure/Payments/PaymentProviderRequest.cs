namespace ShopHub.Payment.Infrastructure.Payments;

public sealed record PaymentProviderRequest(
    Guid PaymentId,
    Guid OrderId,
    decimal Amount,
    string Currency,
    bool SimulateFailure);