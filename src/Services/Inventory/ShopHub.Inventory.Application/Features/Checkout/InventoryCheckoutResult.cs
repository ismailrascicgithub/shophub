namespace ShopHub.Inventory.Features.Checkout;

public sealed record InventoryCheckoutResult(
    bool IsSuccessful,
    string? Reason)
{
    public static InventoryCheckoutResult Success()
        => new(true, null);

    public static InventoryCheckoutResult Rejected(
        string reason)
        => new(false, reason);
}