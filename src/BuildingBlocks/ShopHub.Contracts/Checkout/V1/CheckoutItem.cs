namespace ShopHub.Contracts.Checkout.V1;

public sealed record CheckoutItem(
    Guid ProductId,
    int Quantity,
    Guid? BasketItemId = null);