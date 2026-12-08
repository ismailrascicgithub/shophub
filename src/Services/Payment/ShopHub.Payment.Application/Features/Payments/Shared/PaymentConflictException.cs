namespace ShopHub.Payment.Features.Payments.Shared;

public sealed class PaymentConflictException(string message) : Exception(message);
