using ShopHub.Basket.Application.Features.Baskets;
using System.Security.Claims;
using ShopHub.Common.Authentication;

namespace ShopHub.Basket.Features.Baskets;

public static class BasketEndpoints
{
    public static IEndpointRouteBuilder MapBasketEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/basket")
            .WithTags("Basket")
            .AddEndpointFilter<BasketErrorFilter>()
            .RequireAuthorization(ShopHubPolicies.Customer);

        group.MapGet("/", GetBasket)
            .WithName("GetBasket")
            .WithSummary("Get the current user's basket")
            .WithDescription(
                "Returns the authenticated user's basket with current product information and prices.")
            .Produces<BasketResponse>(
                StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .ProducesProblem(
                StatusCodes.Status503ServiceUnavailable);

        group.MapGet("/checkout", GetCheckoutBasket)
            .WithName("GetCheckoutBasket")
            .WithSummary("Get basket quantities and version for checkout")
            .Produces<CheckoutBasketResponse>()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("/items", AddItem)
            .WithName("AddBasketItem")
            .WithSummary("Add a product to the basket")
            .WithDescription(
                "Adds a product or increases its existing quantity.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .ProducesValidationProblem()
            .ProducesProblem(
                StatusCodes.Status409Conflict)
            .ProducesProblem(
                StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(
                StatusCodes.Status503ServiceUnavailable);

        group.MapPut("/items/{productId:guid}", UpdateItem)
            .WithName("UpdateBasketItem")
            .WithSummary("Set the quantity of a basket item")
            .WithDescription(
                "Replaces the existing quantity with the requested quantity.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .ProducesValidationProblem()
            .ProducesProblem(
                StatusCodes.Status404NotFound)
            .ProducesProblem(
                StatusCodes.Status409Conflict)
            .ProducesProblem(
                StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(
                StatusCodes.Status503ServiceUnavailable);

        group.MapDelete("/items/{productId:guid}", RemoveItem)
            .WithName("RemoveBasketItem")
            .WithSummary("Remove a product from the basket")
            .WithDescription(
                "Removes the product if it exists in the current user's basket.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .ProducesValidationProblem()
            .ProducesProblem(
                StatusCodes.Status409Conflict);

        group.MapDelete("/", ClearBasket)
            .WithName("ClearBasket")
            .WithSummary("Remove all items from the basket")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .ProducesProblem(
                StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> GetBasket(
        ClaimsPrincipal principal,
        BasketResponseService responseService,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);

        if (userId is null)
        {
            return Results.Unauthorized();
        }

        return Results.Ok(await responseService.GetAsync(userId, cancellationToken));
    }

    private static async Task<IResult> GetCheckoutBasket(
        ClaimsPrincipal principal,
        BasketService basketService,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        return Results.Ok(await basketService.GetCheckoutAsync(userId, cancellationToken));
    }

    private static async Task<IResult> AddItem(
        AddBasketItemRequest request,
        ClaimsPrincipal principal,
        BasketService basketService,
        ILogger<BasketService> logger,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);

        if (userId is null)
        {
            return Results.Unauthorized();
        }

        await basketService.AddItemAsync(
            userId,
            request.ProductId,
            request.Quantity,
            cancellationToken);
        logger.LogInformation("Basket item added. ProductId: {ProductId}, Quantity: {Quantity}",
            request.ProductId, request.Quantity);

        return Results.NoContent();
    }

    private static async Task<IResult> UpdateItem(
        Guid productId,
        UpdateBasketItemRequest request,
        ClaimsPrincipal principal,
        BasketService basketService,
        ILogger<BasketService> logger,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);

        if (userId is null)
        {
            return Results.Unauthorized();
        }

        await basketService.UpdateItemAsync(
            userId,
            productId,
            request.Quantity,
            cancellationToken);
        logger.LogInformation("Basket item updated. ProductId: {ProductId}, Quantity: {Quantity}",
            productId, request.Quantity);

        return Results.NoContent();
    }

    private static async Task<IResult> RemoveItem(
        Guid productId,
        ClaimsPrincipal principal,
        BasketService basketService,
        ILogger<BasketService> logger,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);

        if (userId is null)
        {
            return Results.Unauthorized();
        }

        await basketService.RemoveItemAsync(
            userId,
            productId,
            cancellationToken);
        logger.LogInformation("Basket item removal completed. ProductId: {ProductId}", productId);

        return Results.NoContent();
    }

    private static async Task<IResult> ClearBasket(
        ClaimsPrincipal principal,
        BasketService basketService,
        ILogger<BasketService> logger,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);

        if (userId is null)
        {
            return Results.Unauthorized();
        }

        await basketService.ClearAsync(
            userId,
            cancellationToken);
        logger.LogInformation("Basket clear operation completed");

        return Results.NoContent();
    }
}
