using ShopHub.Order.Application.Features.AdminOrders;
using ShopHub.Order.Application;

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
        OrderQueries queries,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 20,
        string? status = null)
    {
        return Results.Ok(await queries.ListAdminAsync(page, pageSize, status, cancellationToken));
    }
}
