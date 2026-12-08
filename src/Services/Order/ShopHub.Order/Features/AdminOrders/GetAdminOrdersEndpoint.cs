using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShopHub.Common.Exceptions;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Features.Checkout;
using ShopHub.Order.Infrastructure.Persistence;

namespace ShopHub.Order.Features.AdminOrders;

public static class GetAdminOrdersEndpoint
{
    public static RouteGroupBuilder MapGetAdminOrders(
        this RouteGroupBuilder group)
    {
        group.MapGet("", HandleAsync)
            .WithName("GetAdminOrders")
            .WithSummary("Get a paginated list of all customer orders")
            .Produces<AdminOrdersPageResponse>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        return group;
    }

    private static async Task<IResult> HandleAsync(
        OrderDbContext dbContext,
        IOptions<CheckoutRecoveryOptions> recoveryOptions,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 20,
        string? status = null)
    {
        if (page is < 1 or > 100_000)
        {
            throw new RequestValidationException(
                "page",
                "Page must be between 1 and 100000.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw new RequestValidationException(
                "pageSize",
                "Page size must be between 1 and 100.");
        }

        var options = recoveryOptions.Value;
        var cutoff = DateTimeOffset.UtcNow - options.RetryDelay;
        var reviewOrderIds = dbContext.StalledCheckouts(cutoff)
            .Where(saga => saga.AutomaticRecoveryAttempts >= options.MaxAutomaticAttempts)
            .Select(saga => saga.OrderId);
        var query = dbContext.Orders.AsNoTracking();

        if (string.Equals(status?.Trim(), "NeedsReview", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(order => reviewOrderIds.Contains(order.Id));
        }
        else if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<OrderStatus>(
                    status.Trim(),
                    ignoreCase: true,
                    out var parsedStatus) ||
                !Enum.IsDefined(parsedStatus))
            {
                throw new RequestValidationException(
                    "status",
                    "Invalid order status.");
            }

            query = query.Where(
                order => order.Status == parsedStatus);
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

        return Results.Ok(new AdminOrdersPageResponse(
            items,
            page,
            pageSize,
            totalCount));
    }
}
