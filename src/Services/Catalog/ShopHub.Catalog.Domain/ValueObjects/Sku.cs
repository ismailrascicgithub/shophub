namespace ShopHub.Catalog.Domain.ValueObjects;

public sealed record Sku
{
    public string Value { get; }

    public Sku(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > 50)
            throw new ProductRuleException("sku", "SKU must contain between 1 and 50 characters.");

        Value = value.Trim().ToUpperInvariant();
    }
}
