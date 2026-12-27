using ShopHub.Order.Application.Features.Orders.Shared;
using ShopHub.Order.Application.Features.Checkout;
using ShopHub.Order.Application.Features.AdminOrders;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;

namespace ShopHub.Order.Application;

public sealed class OrderQueries(IOrderReader reader, CheckoutRecoveryOptions options)
{
    public async Task<OrderResponse> GetCustomerOrderAsync(Guid id, string userId, CancellationToken cancellationToken)
    {
        var order = await reader.FindOrderAsync(id, userId, cancellationToken)
            ?? throw new OrderNotFoundException("Order", id);

        return OrderResponse.FromEntity(order);
    }

    public Task<List<ActiveCheckout>> ListActiveCheckoutsAsync(string userId, CancellationToken cancellationToken) =>
        reader.ListActiveCheckoutsAsync(userId, cancellationToken);

    public Task<OrderListResponse> ListCustomerAsync(
        string userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        ValidatePagination(page, pageSize, 1000000);
        return reader.ListCustomerAsync(userId, page, pageSize, cancellationToken);
    }

    public Task<AdminOrdersPageResponse> ListAdminAsync(
        int page, int pageSize, string? status, CancellationToken cancellationToken)
    {
        ValidatePagination(page, pageSize, 100000);

        var needsReview = string.Equals(status?.Trim(), "NeedsReview", StringComparison.OrdinalIgnoreCase);
        OrderStatus? orderStatus = null;
        if (!needsReview && !string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<OrderStatus>(status.Trim(), ignoreCase: true, out var parsedStatus) ||
                !Enum.IsDefined(parsedStatus))
            {
                throw new OrderValidationException("status", "Invalid order status.");
            }

            orderStatus = parsedStatus;
        }

        return reader.ListAdminAsync(page, pageSize, orderStatus, needsReview,
            DateTimeOffset.UtcNow - options.RetryDelay, options.MaxAutomaticAttempts, cancellationToken);
    }

    public async Task<AdminOrderDetailsResponse> GetAdminOrderAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await reader.FindOrderAsync(id, userId: null, cancellationToken)
            ?? throw new OrderNotFoundException("Order", id);

        var saga = await reader.FindSagaAsync(id, cancellationToken);
        var phase = saga?.CurrentState switch
        {
            CheckoutSagaState.Completed when saga.LastRecoveryAttemptAt is not null => CheckoutSagaState.AwaitingStockCommit,
            CheckoutSagaState.Cancelled when saga.LastRecoveryAttemptAt is not null => CheckoutSagaState.AwaitingStockRelease,
            var current => current
        };
        var recovery =
            saga is not null && phase is { } recoveryPhase && CheckoutSaga.SupportsRecovery(recoveryPhase)
                ? new AdminCheckoutRecoveryResponse(
                    recoveryPhase.ToString(),
                    saga.AutomaticRecoveryAttempts,
                    options.MaxAutomaticAttempts,
                    saga.LastRecoveryAttemptAt,
                    saga.NeedsRecoveryReview(
                        options.MaxAutomaticAttempts, DateTimeOffset.UtcNow - options.RetryDelay),
                    recoveryPhase == CheckoutSagaState.AwaitingPayment && saga.PaymentCancellationRequested)
                : null;

        var shippingAddress = new AdminShippingAddressResponse(
            order.ShippingAddress.FullName,
            order.ShippingAddress.Street,
            order.ShippingAddress.City,
            order.ShippingAddress.PostalCode,
            order.ShippingAddress.Country,
            order.ShippingAddress.PhoneNumber);

        var items = order.Items
            .Select(item => new AdminOrderItemResponse(
                item.ProductId,
                item.ProductName,
                item.UnitPrice,
                item.Quantity,
                item.UnitPrice * item.Quantity))
            .ToList();

        return new AdminOrderDetailsResponse(
            order.Id,
            order.UserId,
            order.Status.ToString(),
            order.TotalAmount,
            order.Currency,
            shippingAddress,
            order.FailureReason,
            order.CreatedAt,
            order.UpdatedAt,
            items,
            recovery);
    }

    private static void ValidatePagination(int page, int pageSize, int maxPage)
    {
        if (page < 1 || page > maxPage)
        {
            throw new OrderValidationException("page", $"Page must be between 1 and {maxPage}.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw new OrderValidationException("pageSize", "Page size must be between 1 and 100.");
        }
    }
}
