namespace ShopHub.Order.Domain;

public sealed class OrderRuleException(string message) : Exception(message);

public sealed class OrderConflictException(string message) : Exception(message);
