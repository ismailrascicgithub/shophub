using ShopHub.Order.Infrastructure.Features.Checkout;
using ShopHub.Order.Application.Features.Orders.Shared;
using ShopHub.Order.Application.Features.AdminOrders;
using Microsoft.EntityFrameworkCore;
using ShopHub.Order.Application;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;
using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Infrastructure.Persistence;

public sealed class OrderReadStore(OrderDbContext dbContext) : IOrderReader
{
    public Task<List<ActiveCheckout>> ListActiveCheckoutsAsync(string userId, CancellationToken cancellationToken) =>
        dbContext.Orders.AsNoTracking()
            .Where(order => order.UserId == userId &&
                order.Status != OrderStatus.Confirmed && order.Status != OrderStatus.Cancelled)
            .Select(order => new ActiveCheckout(order.Id, order.BasketVersion,
                order.Status == OrderStatus.PaymentProcessing,
                order.Items.Select(item => item.ProductId).ToArray()))
            .ToListAsync(cancellationToken);

    public Task<OrderEntity?> FindOrderAsync(Guid id, string? userId, CancellationToken cancellationToken) =>
        dbContext.Orders.AsNoTracking().Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.Id == id && (userId == null || order.UserId == userId),
                cancellationToken);

    public Task<CheckoutSaga?> FindSagaAsync(Guid orderId, CancellationToken cancellationToken) =>
        dbContext.CheckoutSagas.AsNoTracking()
            .SingleOrDefaultAsync(saga => saga.OrderId == orderId, cancellationToken);

    public async Task<OrderListResponse> ListCustomerAsync(
        string userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.Orders
            .AsNoTracking()
            .Where(order => order.UserId == userId);

        var totalCount = await query.CountAsync(
            cancellationToken);

        var items = await query
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(order => new OrderSummaryResponse(
                order.Id,
                order.Status.ToString(),
                order.TotalAmount,
                order.Currency,
                order.Items.Sum(item => item.Quantity),
                order.CreatedAt,
                order.UpdatedAt))
            .ToListAsync(cancellationToken);

        var response = new OrderListResponse(
            items,
            page,
            pageSize,
            totalCount,
            (int)Math.Ceiling(totalCount / (double)pageSize));

        return response;
    }

    public async Task<AdminOrdersPageResponse> ListAdminAsync(
        int page, int pageSize, OrderStatus? status, bool needsReview,
        DateTimeOffset cutoff, int maxAttempts, CancellationToken cancellationToken)
    {
        var reviewOrderIds = dbContext.StalledCheckouts(cutoff)
            .Where(saga => saga.AutomaticRecoveryAttempts >= maxAttempts)
            .Select(saga => saga.OrderId);
        var query = dbContext.Orders.AsNoTracking();

        if (needsReview)
        {
            query = query.Where(order => reviewOrderIds.Contains(order.Id));
        }
        else if (status is { } orderStatus)
        {
            query = query.Where(order => order.Status == orderStatus);
        }

        var totalCount = await query.CountAsync(
            cancellationToken);

        var orders = await query
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(order => new
            {
                order.Id,
                order.UserId,
                order.Status,
                order.TotalAmount,
                order.Currency,
                order.CreatedAt,
                order.UpdatedAt,
                NeedsReview = reviewOrderIds.Contains(order.Id)
            })
            .ToListAsync(cancellationToken);

        var items = orders
            .Select(order => new AdminOrderSummaryResponse(
                order.Id,
                order.UserId,
                order.Status.ToString(),
                order.TotalAmount,
                order.Currency,
                order.CreatedAt,
                order.UpdatedAt,
                order.NeedsReview))
            .ToList();

        return new AdminOrdersPageResponse(
            items,
            page,
            pageSize,
            totalCount);
    }
}
