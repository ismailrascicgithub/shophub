namespace ShopHub.Contracts.Checkout.V1;

public sealed record ReserveStock(
    Guid OrderId,
    CheckoutItem[] Items,
    string CorrelationId);

public sealed record ProcessPayment(
    Guid OrderId,
    string UserId,
    decimal Amount,
    string Currency,
    bool SimulateFailure,
    string CorrelationId,
    bool CancelRequested = false,
    DateTimeOffset ChargeBefore = default);

public sealed record CommitStock(
    Guid OrderId,
    string CorrelationId);

public sealed record ReleaseStock(
    Guid OrderId,
    string CorrelationId,
    bool IfReserved = false);
