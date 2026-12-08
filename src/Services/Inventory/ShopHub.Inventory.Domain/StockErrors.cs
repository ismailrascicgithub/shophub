namespace ShopHub.Inventory.Domain;

public sealed class StockValidationException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}

public sealed class StockConflictException(string message) : Exception(message);

public sealed class StockRuleException(string message) : Exception(message);
