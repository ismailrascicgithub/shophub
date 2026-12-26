using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Application;

public interface IOrderRepository
{
    void AddOrder(OrderEntity order, PaymentOutcome outcome);
    Task<PaymentOutcome> GetPaymentOutcomeAsync(Guid orderId, CancellationToken cancellationToken);
    Task<OrderEntity?> LoadOrderAsync(Guid orderId, CancellationToken cancellationToken);
    Task<OrderEntity> GetOrderSnapshotAsync(Guid orderId, CancellationToken cancellationToken);
    Task<OrderEntity?> FindByCheckoutIdAsync(string userId, Guid checkoutId, CancellationToken cancellationToken);
    Task<Guid?> FindActiveBasketOrderAsync(string userId, string basketVersion, CancellationToken cancellationToken);
}
