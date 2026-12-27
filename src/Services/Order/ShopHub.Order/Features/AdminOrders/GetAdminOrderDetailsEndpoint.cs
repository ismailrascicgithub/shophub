using ShopHub.Order.Application.Features.AdminOrders;
using ShopHub.Order.Application;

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
        OrderQueries queries,
        CancellationToken cancellationToken)
    {
        return Results.Ok(await queries.GetAdminOrderAsync(id, cancellationToken));
    }
}
