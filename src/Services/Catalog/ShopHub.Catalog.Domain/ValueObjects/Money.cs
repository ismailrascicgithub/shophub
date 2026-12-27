namespace ShopHub.Catalog.Domain.ValueObjects;

public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency = "BAM")
    {
        if (currency != "BAM")
            throw new ProductRuleException("currency", "Catalog prices must be in BAM.");
        if (amount is < 0 or > 9999999999999999.99m || decimal.Round(amount, 2) != amount)
            throw new ProductRuleException("price", "Invalid amount. Use at most two decimal places.");

        Amount = amount;
        Currency = currency;
    }
}
