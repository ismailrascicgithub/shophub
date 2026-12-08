namespace ShopHub.Basket.Validation;

internal static class BasketValidator
{
    public const int MinQuantity = 1;

    public const int MaxQuantity = 99;

    public const int MaxDistinctItems = 50;

    public static Dictionary<string, string[]> Validate(
        Guid productId,
        int quantity)
    {
        var errors = new Dictionary<string, string[]>();

        if (productId == Guid.Empty)
        {
            errors["productId"] =
                ["Product ID is required."];
        }

        if (quantity < MinQuantity ||
            quantity > MaxQuantity)
        {
            errors["quantity"] =
                ["Quantity must be between 1 and 99."];
        }

        return errors;
    }
}