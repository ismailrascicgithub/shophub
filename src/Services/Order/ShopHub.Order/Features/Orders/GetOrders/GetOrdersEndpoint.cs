using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ShopHub.Common.Authentication;
using ShopHub.Common.Exceptions;
using ShopHub.Order.Features.Orders.Shared;
using ShopHub.Order.Infrastructure.Persistence;

namespace ShopHub.Order.Features.Orders.GetOrders;

public static class GetOrdersEndpoint
{
    public static RouteGroupBuilder MapGetOrders(
        this RouteGroupBuilder group)
    {
        group.MapGet("", HandleAsync)
            .WithName("GetCustomerOrders")
            .WithSummary("Get the current customer's orders")
            .Produces<OrderListResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return group;
    }

    private static async Task<IResult> HandleAsync(
        ClaimsPrincipal principal,
        OrderDbContext dbContext,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 20)
    {
        if (page < 1 || page > 1000000)
        {
            throw new RequestValidationException(
                "page",
                "Page must be between 1 and 1000000.");
        }

        if (pageSize < 1 || pageSize > 100)
        {
            throw new RequestValidationException(
                "pageSize",
                "Page size must be between 1 and 100.");
        }

        var userId = principal.GetRequiredUserId();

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

        return Results.Ok(response);
    }
}