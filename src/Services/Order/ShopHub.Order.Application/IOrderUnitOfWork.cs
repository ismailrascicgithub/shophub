using ShopHub.Order.Domain.Entities;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Application;

public interface IOrderUnitOfWork
{
    void AddOrder(OrderEntity order, PaymentOutcome outcome);
    Task<PaymentOutcome> GetPaymentOutcomeAsync(Guid orderId, CancellationToken cancellationToken);
    void AddSaga(CheckoutSaga saga);
    Task<OrderEntity?> LoadOrderAsync(Guid orderId, CancellationToken cancellationToken);
    Task<CheckoutSaga?> LoadSagaAsync(Guid orderId, CancellationToken cancellationToken, DateTimeOffset? cutoff = null);
    Task<OrderEntity> GetOrderSnapshotAsync(Guid orderId, CancellationToken cancellationToken);
    Task<OrderEntity?> FindByCheckoutIdAsync(string userId, Guid checkoutId, CancellationToken cancellationToken);
    Task<Guid?> FindActiveBasketOrderAsync(string userId, string basketVersion, CancellationToken cancellationToken);
    ValueTask PublishAsync<T>(T message) where T : notnull;
    Task SaveAsync(CancellationToken cancellationToken);
}
