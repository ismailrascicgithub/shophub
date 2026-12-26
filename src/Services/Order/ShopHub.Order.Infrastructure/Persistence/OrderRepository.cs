using Microsoft.EntityFrameworkCore;
using ShopHub.Order.Application;
using ShopHub.Order.Domain.Enums;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Infrastructure.Persistence;

public sealed class OrderRepository(OrderSession session) : IOrderRepository
{
    private OrderDbContext Db => session.Outbox.DbContext;

    public void AddOrder(OrderEntity order, PaymentOutcome outcome) =>
        Db.Orders.Add(order).Property<PaymentOutcome>("RequestedPaymentOutcome").CurrentValue = outcome;

    public Task<PaymentOutcome> GetPaymentOutcomeAsync(Guid orderId, CancellationToken cancellationToken) =>
        Db.Orders.Where(o => o.Id == orderId)
            .Select(o => EF.Property<PaymentOutcome>(o, "RequestedPaymentOutcome"))
            .SingleAsync(cancellationToken);

    public Task<OrderEntity?> LoadOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
        Db.Orders.Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.Id == orderId, cancellationToken);

    public Task<OrderEntity> GetOrderSnapshotAsync(Guid orderId, CancellationToken cancellationToken) =>
        Db.Orders.AsNoTracking().Include(order => order.Items)
            .SingleAsync(order => order.Id == orderId, cancellationToken);

    public Task<OrderEntity?> FindByCheckoutIdAsync(
        string userId, Guid checkoutId, CancellationToken cancellationToken) =>
        Db.Orders.AsNoTracking().Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.UserId == userId && order.CheckoutId == checkoutId,
                cancellationToken);

    public Task<Guid?> FindActiveBasketOrderAsync(
        string userId, string basketVersion, CancellationToken cancellationToken) =>
        Db.Orders.Where(order => order.UserId == userId &&
                                 order.BasketVersion == basketVersion &&
                                 order.Status != OrderStatus.Cancelled)
            .Select(order => (Guid?)order.Id)
            .SingleOrDefaultAsync(cancellationToken);
}
