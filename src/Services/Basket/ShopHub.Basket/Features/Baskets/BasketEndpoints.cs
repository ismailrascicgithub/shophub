using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ShopHub.Basket.Infrastructure.Persistence;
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
                StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        return app;
    }

    private static async Task<IResult> GetBasket(
        ClaimsPrincipal principal,
        BasketDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);

        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var basket = await dbContext.Baskets
            .AsNoTracking()
            .Include(x => x.Items)
            .SingleOrDefaultAsync(
                x => x.UserId == userId,
                cancellationToken);

        return Results.Ok(
            basket is null
                ? BasketResponse.Empty()
                : basket.ToResponse());
    }
}