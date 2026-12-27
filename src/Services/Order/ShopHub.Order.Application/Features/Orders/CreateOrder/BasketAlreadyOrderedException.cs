namespace ShopHub.Order.Application.Features.Orders.CreateOrder;

public sealed class BasketAlreadyOrderedException(Guid orderId)
    : Exception("An order already exists for this version of your basket.")
{
    public Guid OrderId { get; } = orderId;
}
