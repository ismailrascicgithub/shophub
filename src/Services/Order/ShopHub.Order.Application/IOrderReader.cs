using ShopHub.Order.Application.Features.Orders.Shared;
using ShopHub.Order.Application.Features.AdminOrders;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Application;

public sealed record ActiveCheckout(Guid OrderId, string? BasketVersion, bool AwaitingPayment, Guid[] ProductIds);

public interface IOrderReader
{
    Task<List<ActiveCheckout>> ListActiveCheckoutsAsync(string userId, CancellationToken cancellationToken);
    Task<OrderEntity?> FindOrderAsync(Guid id, string? userId, CancellationToken cancellationToken);
    Task<CheckoutSaga?> FindSagaAsync(Guid orderId, CancellationToken cancellationToken);
    Task<OrderListResponse> ListCustomerAsync(string userId, int page, int pageSize, CancellationToken cancellationToken);
    Task<AdminOrdersPageResponse> ListAdminAsync(int page, int pageSize, OrderStatus? status, bool needsReview,
        DateTimeOffset cutoff, int maxAttempts, CancellationToken cancellationToken);
}
