namespace ShopHub.Payment.Application.Features.Payments.Shared;

public sealed class PaymentConflictException(string message) : Exception(message);
