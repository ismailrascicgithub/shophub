using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Features.AdminOrders;
using ShopHub.Order.Features.Orders.Shared;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Application;

public interface IOrderReader
{
    Task<OrderEntity?> FindOrderAsync(Guid id, string? userId, CancellationToken cancellationToken);
    Task<CheckoutSaga?> FindSagaAsync(Guid orderId, CancellationToken cancellationToken);
    Task<OrderListResponse> ListCustomerAsync(string userId, int page, int pageSize, CancellationToken cancellationToken);
    Task<AdminOrdersPageResponse> ListAdminAsync(int page, int pageSize, OrderStatus? status, bool needsReview,
        DateTimeOffset cutoff, int maxAttempts, CancellationToken cancellationToken);
}
