namespace ShopHub.Payment.Application.Features.Payments.ProcessPayment;

public sealed record ProcessPaymentCommand(
    Guid OrderId,
    string UserId,
    decimal Amount,
    string Currency,
    bool SimulateFailure,
    DateTimeOffset ChargeBefore,
    bool CancelRequested = false);
