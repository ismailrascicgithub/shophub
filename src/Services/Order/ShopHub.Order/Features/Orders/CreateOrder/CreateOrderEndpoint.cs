using System.Security.Claims;
using ShopHub.Common.Authentication;
using ShopHub.Order.Features.Orders.Shared;

namespace ShopHub.Order.Features.Orders.CreateOrder;

public static class CreateOrderEndpoint
{
    public static RouteGroupBuilder MapCreateOrder(
        this RouteGroupBuilder group)
    {
        group.MapPost("", HandleAsync)
            .WithName("CreateOrder")
            .WithSummary("Create an order from the current basket")
            .Produces<OrderResponse>(
                StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return group;
    }

    private static async Task<IResult> HandleAsync(
        CreateOrderRequest request,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        CreateOrderHandler handler,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetRequiredUserId();

        var authorization = httpContext.Request
            .Headers.Authorization.ToString();

        var order = await handler.HandleAsync(
            userId,
            authorization,
            request,
            cancellationToken);

        return Results.Created(
            $"/api/orders/{order.Id}",
            order);
    }
}