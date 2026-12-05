using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ShopHub.Common.Authentication;
using ShopHub.Common.Exceptions;
using ShopHub.Order.Features.Orders.Shared;
using ShopHub.Order.Infrastructure.Persistence;

namespace ShopHub.Order.Features.Orders.GetOrderById;

public static class GetOrderByIdEndpoint
{
    public static RouteGroupBuilder MapGetOrderById(
        this RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", HandleAsync)
            .WithName("GetCustomerOrderById")
            .WithSummary("Get details of a customer order")
            .Produces<OrderResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> HandleAsync(
        Guid id,
        ClaimsPrincipal principal,
        OrderDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetRequiredUserId();

        var order = await dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .SingleOrDefaultAsync(
                order => order.Id == id &&
                         order.UserId == userId,
                cancellationToken);

        if (order is null)
        {
            throw new NotFoundException("Order", id);
        }

        return Results.Ok(OrderResponse.FromEntity(order));
    }
}