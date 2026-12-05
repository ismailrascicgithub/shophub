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
            .RequireAuthorization(ShopHubPolicies.Customer);

        group.MapGet("/", GetBasket)
            .WithName("GetBasket")
            .WithSummary("Get the current user's basket")
            .Produces<BasketResponse>(
                StatusCodes.Status200OK);

        group.MapPost("/items", AddItem)
            .WithName("AddBasketItem")
            .WithSummary("Add a product to the basket")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/items/{productId:guid}", UpdateItem)
            .WithName("UpdateBasketItem")
            .WithSummary("Set the quantity of a basket item")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/items/{productId:guid}", RemoveItem)
            .WithName("RemoveBasketItem")
            .WithSummary("Remove a product from the basket")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/", ClearBasket)
            .WithName("ClearBasket")
            .WithSummary("Remove all items from the basket")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> GetBasket(
     ClaimsPrincipal principal,
     BasketService basketService,
     BasketResponseService responseService,
     CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);

        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var basket = await basketService.GetAsync(
            userId,
            cancellationToken);

        var response =
            await responseService.CreateResponseAsync(
                basket,
                cancellationToken);

        return Results.Ok(response);
    }

    private static async Task<IResult> AddItem(
        AddBasketItemRequest request,
        ClaimsPrincipal principal,
        BasketService basketService,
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

        return Results.NoContent();
    }

    private static async Task<IResult> UpdateItem(
        Guid productId,
        UpdateBasketItemRequest request,
        ClaimsPrincipal principal,
        BasketService basketService,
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

        return Results.NoContent();
    }

    private static async Task<IResult> RemoveItem(
        Guid productId,
        ClaimsPrincipal principal,
        BasketService basketService,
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

        return Results.NoContent();
    }

    private static async Task<IResult> ClearBasket(
        ClaimsPrincipal principal,
        BasketService basketService,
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

        return Results.NoContent();
    }
}