namespace ShopHub.Contracts.Checkout.V1;

public sealed record OrderCreated(
    Guid OrderId,
    string CorrelationId);

public sealed record StockReserved(
    Guid OrderId,
    string CorrelationId);

public sealed record StockRejected(
    Guid OrderId,
    string Reason,
    string CorrelationId);

public sealed record PaymentSucceeded(
    Guid OrderId,
    Guid PaymentId,
    string TransactionReference,
    string CorrelationId);

public sealed record PaymentFailed(
    Guid OrderId,
    Guid PaymentId,
    string Reason,
    string CorrelationId);

public sealed record StockCommitted(
    Guid OrderId,
    string CorrelationId);

public sealed record StockReleased(
    Guid OrderId,
    string CorrelationId);

public sealed record OrderConfirmed(
    Guid OrderId,
    string UserId,
    CheckoutItem[] Items,
    string CorrelationId);

public sealed record OrderCancelled(
    Guid OrderId,
    string Reason,
    string CorrelationId);