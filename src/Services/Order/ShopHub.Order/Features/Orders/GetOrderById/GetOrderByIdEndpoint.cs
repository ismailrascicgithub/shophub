using ShopHub.Order.Application.Features.Orders.Shared;
using ShopHub.Order.Application;
using System.Security.Claims;
using ShopHub.Common.Authentication;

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
        OrderQueries queries,
        CancellationToken cancellationToken)
    {
        return Results.Ok(await queries.GetCustomerOrderAsync(id, principal.GetRequiredUserId(), cancellationToken));
    }
}
