namespace ShopHub.Payment.Domain;

public sealed class PaymentRuleException(string message) : Exception(message);
