namespace ShopHub.Catalog.Domain;

public sealed class ProductRuleException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}
