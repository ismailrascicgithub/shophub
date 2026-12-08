namespace ShopHub.Order.Features.Orders.CreateOrder;

internal sealed class BasketAlreadyOrderedException(Guid orderId)
    : Exception("An order already exists for this version of your basket.")
{
    public Guid OrderId { get; } = orderId;
}
