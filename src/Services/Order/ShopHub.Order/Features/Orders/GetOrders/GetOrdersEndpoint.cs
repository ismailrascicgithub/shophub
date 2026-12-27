using ShopHub.Order.Application.Features.Orders.Shared;
using ShopHub.Order.Application;
using System.Security.Claims;
using ShopHub.Common.Authentication;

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

        group.MapGet("/active-checkouts", (ClaimsPrincipal principal, OrderQueries queries, CancellationToken ct) =>
            queries.ListActiveCheckoutsAsync(principal.GetRequiredUserId(), ct))
            .WithName("GetActiveCheckouts");

        return group;
    }

    private static async Task<IResult> HandleAsync(
        ClaimsPrincipal principal,
        OrderQueries queries,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 20)
    {
        return Results.Ok(await queries.ListCustomerAsync(principal.GetRequiredUserId(), page, pageSize, cancellationToken));
    }
}
