using ShopHub.Order.Application.Features.Orders.Shared;
using ShopHub.Order.Application.Features.Orders.CreateOrder;
using System.Security.Claims;
using ShopHub.Common.Authentication;
using ShopHub.Common.Correlation;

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
        CorrelationContext correlationContext,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetRequiredUserId();

        var authorization = httpContext.Request
            .Headers.Authorization.ToString();

        try
        {
            var order = await handler.HandleAsync(
                userId,
                authorization,
                request,
                correlationContext.CorrelationId,
                cancellationToken);

            return Results.Created($"/api/orders/{order.Id}", order);
        }
        catch (CheckoutChangedException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                type: "urn:shophub:checkout:items-changed", detail: exception.Message);
        }
        catch (BasketAlreadyOrderedException exception)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                type: "urn:shophub:checkout:basket-already-ordered",
                detail: exception.Message,
                extensions: new Dictionary<string, object?> { ["orderId"] = exception.OrderId });
        }
    }
}
