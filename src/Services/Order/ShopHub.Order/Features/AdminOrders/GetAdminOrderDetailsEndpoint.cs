using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShopHub.Common.Exceptions;
using ShopHub.Order.Domain.Entities;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Features.Checkout;
using ShopHub.Order.Infrastructure.Persistence;

namespace ShopHub.Order.Features.AdminOrders;

public static class GetAdminOrderDetailsEndpoint
{
    public static RouteGroupBuilder MapGetAdminOrderDetails(
        this RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", HandleAsync)
            .WithName("GetAdminOrderDetails")
            .WithSummary("Get details of any customer order")
            .Produces<AdminOrderDetailsResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> HandleAsync(
        Guid id,
        OrderDbContext dbContext,
        IOptions<CheckoutRecoveryOptions> recoveryOptions,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .SingleOrDefaultAsync(
                order => order.Id == id,
                cancellationToken);

        if (order is null)
        {
            throw new NotFoundException("Order", id);
        }

        var saga = await dbContext.CheckoutSagas.AsNoTracking()
            .SingleOrDefaultAsync(saga => saga.OrderId == id, cancellationToken);
        var options = recoveryOptions.Value;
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
                        options.MaxAutomaticAttempts, DateTimeOffset.UtcNow - options.RetryDelay))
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

        return Results.Ok(new AdminOrderDetailsResponse(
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
            recovery));
    }
}
