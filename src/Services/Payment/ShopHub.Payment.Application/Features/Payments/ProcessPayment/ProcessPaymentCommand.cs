namespace ShopHub.Payment.Application.Features.Payments.ProcessPayment;

public sealed record ProcessPaymentCommand(
    Guid OrderId,
    string UserId,
    decimal Amount,
    string Currency,
    bool SimulateFailure,
    bool CancelRequested = false);
